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
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Speech.Synthesis;
using System.Windows.Forms;

namespace Input
{
    public partial class FormImpostazioniVoce : Form
    {
        // Contenitore leggero per popolare la ComboBox mostrando un
        // testo leggibile ("Nome (Maschile)") mentre internamente
        // si tiene il VoiceInfo.Name da passare a GestoreEstrazione.
        private sealed class VoceComboItem
        {
            public VoiceInfo Voce { get; }

            public VoceComboItem(VoiceInfo voce)
            {
                Voce = voce;
            }

            public override string ToString()
            {
                string genere = Voce.Gender switch
                {
                    VoiceGender.Male => "Maschile",
                    VoiceGender.Female => "Femminile",
                    _ => "Neutra"
                };

                return $"{Voce.Name} ({genere})";
            }
        }

        // Sollevato dopo un reset dell'estrazione confermato ed
        // effettivamente eseguito tramite button_resetta, così chi ha
        // aperto questa form (tipicamente FormESTRAI) può aggiornare la
        // propria interfaccia esattamente come avviene in FormESTRATTI
        // dopo il proprio bottone "Reset".
        public event EventHandler? ResetEseguito;

        // True mentre il codice imposta le caselle delle preghiere: evita
        // che CheckedChanged scatti a catena durante l'impostazione.
        private bool _aggiornandoPreghiere;

        // Selettore dello stile delle scene dei misteri (Casuale / ChatGPT / Claude / Gemini),
        // creato da codice come la tendina "Scaling".
        private ComboBox _comboStileScene = null!;

        public FormImpostazioniVoce()
        {
            InitializeComponent();

            // Font fissi del Designer resi proporzionali allo scaling scelto.
            ZoomApp.AdattaFont(Controls.Cast<Control>().ToArray());

            // Le etichette "Reset / Ricomincia dal principio" non servono piu':
            // il bottone Reset va in fondo, accanto a OK e Annulla.
            Controls.Remove(label1);
            Controls.Remove(label2);
            label1.Dispose();
            label2.Dispose();

            AggiungiSceltaScaling();
            AggiungiSceltaStileScene();
            PosizionaBottoniInBasso();
        }

        // In fondo alla form, su un'unica riga: Reset a sinistra, OK e Annulla
        // a destra. OK e Annulla confermano o annullano tutte le impostazioni.
        private void PosizionaBottoniInBasso()
        {
            float fattore = CurrentAutoScaleDimensions.Height / 37F;

            if (fattore <= 0F)
            {
                fattore = 1F;
            }

            int Sc(int px) => (int)Math.Round(px * fattore);

            int sotto = 0;
            foreach (Control c in Controls)
            {
                if (c != button_ok && c != button_annulla && c != button_resetta)
                {
                    sotto = Math.Max(sotto, c.Bottom);
                }
            }

            int margine = Sc(16);
            int y = sotto + Sc(30);

            button_resetta.Location = new Point(button_provaVoce.Left, y);
            button_annulla.Location = new Point(ClientSize.Width - margine - button_annulla.Width, y);
            button_ok.Location = new Point(button_annulla.Left - Sc(8) - button_ok.Width, y);

            // Prima si allunga la form, poi si fissano gli ancoraggi: al
            // contrario i bottoni verrebbero spinti fuori dal bordo.
            // Sotto OK e Annulla resta una riga per "?" e "i" (misure derivate
            // dal font, quindi seguono lo scaling).
            int lato = (int)Math.Round(Font.Height * 1.6);
            int bordo = (int)Math.Round(Font.Height * 0.5);

            ClientSize = new Size(ClientSize.Width, button_ok.Bottom + margine + lato + bordo);

            button_resetta.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            button_ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            button_annulla.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

            button_resetta.BringToFront();
            button_ok.BringToFront();
            button_annulla.BringToFront();

            CreaPulsantiGuidaInfo(lato, bordo);
        }

        // =========================================================
        // PULSANTI "?" (guida) E "i" (informazioni), in basso a destra
        // come nella Manutenzione di Emmaus
        // =========================================================

        private readonly ToolTip _toolTipGuidaInfo = new ToolTip { ShowAlways = true };

        // La "i" corsiva del pulsante informazioni e' disegnata come
        // vettore (curve di Bezier + puntino), quindi non dipende da
        // nessun font. Coordinate in un riquadro 100 x 100.
        private static readonly PointF[] CurvaInfo =
        {
            new PointF(36f, 52f),
            new PointF(38f, 42f), new PointF(45f, 36f), new PointF(51f, 38f),
            new PointF(49f, 50f), new PointF(45f, 62f), new PointF(44f, 72f),
            new PointF(43f, 82f), new PointF(55f, 82f), new PointF(66f, 66f)
        };

        // Il "?" del pulsante guida e' disegnato nello stesso modo e con lo
        // stesso tratto (spessore 8, estremita' arrotondate, leggera
        // inclinazione corsiva), cosi' i due pulsanti sembrano una coppia.
        private static readonly PointF[] CurvaGuida =
        {
            new PointF(34f, 34f),
            new PointF(35f, 23f), new PointF(44f, 16f), new PointF(54f, 17f),
            new PointF(66f, 18f), new PointF(72f, 27f), new PointF(69f, 37f),
            new PointF(66f, 47f), new PointF(56f, 50f), new PointF(53f, 61f)
        };

        private void CreaPulsantiGuidaInfo(int lato, int bordo)
        {
            int alto = ClientSize.Height - lato - bordo;
            int sinistraInfo = ClientSize.Width - lato - bordo;
            int sinistraGuida = sinistraInfo - lato - bordo / 2;

            // Prima "?" e poi "i": il Tab va da sinistra a destra.
            CreaPulsanteIcona("Guida", "Guida (F1)", new Rectangle(sinistraGuida, alto, lato, lato),
                CurvaGuida, new RectangleF(42f, 71f, 13f, 13f), () => FormGUIDA.Mostra());

            CreaPulsanteIcona("Informazioni", "Info", new Rectangle(sinistraInfo, alto, lato, lato),
                CurvaInfo, new RectangleF(51f, 14f, 13f, 13f), ApriInfo);

            FormClosed += (s, e) => _toolTipGuidaInfo.Dispose();
        }

        private void CreaPulsanteIcona(string nomeAccessibile, string suggerimento, Rectangle posizione,
            PointF[] curva, RectangleF punto, Action alClick)
        {
            var pulsante = new Button
            {
                AccessibleName = nomeAccessibile,
                Bounds = posizione,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                UseVisualStyleBackColor = true
            };

            bool sopra = false;

            pulsante.Click += (s, e) => alClick();
            pulsante.MouseEnter += (s, e) => { sopra = true; pulsante.Invalidate(); };
            pulsante.MouseLeave += (s, e) => { sopra = false; pulsante.Invalidate(); };

            pulsante.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                float misura = Math.Min(pulsante.Width, pulsante.Height) * 0.62f;
                var stato = g.Save();
                g.TranslateTransform((pulsante.Width - misura) / 2f, (pulsante.Height - misura) / 2f);
                g.ScaleTransform(misura / 100f, misura / 100f);

                Color colore = sopra || pulsante.Focused
                    ? Color.FromArgb(184, 146, 30)
                    : Color.FromArgb(25, 55, 109);

                using (var penna = new Pen(colore, 8f))
                using (var pennello = new SolidBrush(colore))
                {
                    penna.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                    penna.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                    penna.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;

                    g.DrawBeziers(penna, curva);
                    g.FillEllipse(pennello, punto);
                }

                g.Restore(stato);
            };

            _toolTipGuidaInfo.SetToolTip(pulsante, suggerimento);
            Controls.Add(pulsante);
            pulsante.BringToFront();
        }

        private void ApriInfo()
        {
            GestoreEstrazione.FermaProvaVoce();

            using var info = new FormINFO();
            info.ShowDialog(this);
        }

        // F1: guida sulle Impostazioni.
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F1)
            {
                FormGUIDA.Mostra("impostazioni");
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        // Tendina "Scaling": il nuovo valore viene applicato riavviando
        // l'app e va confermato entro 10 secondi (vedi ZoomApp).
        private void AggiungiSceltaScaling()
        {
            // I controlli del Designer sono gia' stati scalati da WinForms:
            // le misure aggiunte qui vanno scalate a mano.
            float fattore = CurrentAutoScaleDimensions.Height / 37F;

            if (fattore <= 0F)
            {
                fattore = 1F;
            }

            int Sc(int px) => (int)Math.Round(px * fattore);

            var titolo = new Label
            {
                AutoSize = false,
                Text = "Scaling",
                Font = label_titolo.Font,
                Size = label_titolo.Size,
                Location = new Point(button_provaVoce.Left, checkBox_muto.Bottom + Sc(40))
            };

            var combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = comboBox_voci.Font,
                Width = Sc(120)
            };

            combo.Location = new Point(button_provaVoce.Left, titolo.Bottom + Sc(8));

            float corrente = ZoomApp.Leggi();
            var valori = new List<float>(ZoomApp.Valori);

            // Un valore scritto a mano in zoom.txt compare comunque.
            if (!valori.Contains(corrente))
            {
                valori.Add(corrente);
                valori.Sort();
            }

            foreach (float v in valori)
            {
                combo.Items.Add(ZoomApp.Descrizione(v));
            }

            combo.SelectedIndex = valori.IndexOf(corrente);

            combo.SelectionChangeCommitted += (s, e) =>
            {
                int i = combo.SelectedIndex;

                if (i < 0 || i >= valori.Count || valori[i] == ZoomApp.Leggi())
                {
                    return;
                }

                GestoreEstrazione.FermaProvaVoce();
                ZoomApp.ProponiNuovoValore(valori[i]);
                Application.Restart();
            };

            Controls.Add(titolo);
            Controls.Add(combo);

            ClientSize = new Size(ClientSize.Width, combo.Bottom + Sc(30));
        }

        // Tendina "Stile scene misteri": sceglie lo stile delle illustrazioni
        // del Santo Rosario: Casuale (uno diverso ogni giorno), ChatGPT, Claude o Gemini.
        // La scelta viene salvata alla pressione di OK.
        private void AggiungiSceltaStileScene()
        {
            float fattore = CurrentAutoScaleDimensions.Height / 37F;

            if (fattore <= 0F)
            {
                fattore = 1F;
            }

            int Sc(int px) => (int)Math.Round(px * fattore);

            // Sotto l'ultimo controllo presente (la tendina Scaling).
            int sotto = 0;
            foreach (Control c in Controls)
            {
                if (c != button_ok && c != button_annulla && c != button_resetta)
                {
                    sotto = Math.Max(sotto, c.Bottom);
                }
            }

            var titolo = new Label
            {
                AutoSize = false,
                Text = "Stile Scene dei Misteri",
                Font = label_titolo.Font,
                Size = new Size(label_preghiere.Width, label_titolo.Height),
                Location = new Point(button_provaVoce.Left, sotto + Sc(40))
            };

            _comboStileScene = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = comboBox_voci.Font,
                Width = Sc(220)
            };

            _comboStileScene.Location = new Point(button_provaVoce.Left, titolo.Bottom + Sc(8));
            // Ordine alfabetico.
            _comboStileScene.Items.Add("Casuale");
            _comboStileScene.Items.Add("Chatgpt");
            _comboStileScene.Items.Add("Claude");
            _comboStileScene.Items.Add("Gemini");

            if (ImpostazioniScene.Casuale)
            {
                _comboStileScene.SelectedIndex = 0;
            }
            else
            {
                switch (ImpostazioniScene.OrigineSalvata)
                {
                    case OrigineScena.ChatGPT: _comboStileScene.SelectedIndex = 1; break;
                    case OrigineScena.Gemini: _comboStileScene.SelectedIndex = 3; break;
                    default: _comboStileScene.SelectedIndex = 2; break;
                }
            }

            Controls.Add(titolo);
            Controls.Add(_comboStileScene);

            ClientSize = new Size(ClientSize.Width, _comboStileScene.Bottom + Sc(30));
        }

        private void FormImpostazioniVoce_Load(object sender, EventArgs e)
        {
            if (File.Exists("purgatoriopax.ico"))
            {
                this.Icon = FormESTRAI.CaricaIconaTrasparente("purgatoriopax.ico");
            }

            _aggiornandoPreghiere = true;
            try
            {
                // L'eterno riposo è sempre attivo e non disattivabile.
                checkBox_eternoRiposo.Checked = true;
                checkBox_sangue.Checked = GestoreEstrazione.PreghieraSangue;
                checkBox_gesuMaria.Checked = GestoreEstrazione.PreghieraGesuMaria;
            }
            finally
            {
                _aggiornandoPreghiere = false;
            }

            CaricaVoci();

            checkBox_muto.Checked = GestoreEstrazione.Muto;
            AggiornaStatoControlli();
        }

        private void CaricaVoci()
        {
            comboBox_voci.Items.Clear();

            var voci = GestoreEstrazione.ElencoVociItaliane();

            if (voci.Count == 0)
            {
                comboBox_voci.Items.Add("Nessuna voce italiana installata");
                comboBox_voci.SelectedIndex = 0;
                comboBox_voci.Enabled = false;
                button_provaVoce.Enabled = false;
                return;
            }

            foreach (VoiceInfo voce in voci)
            {
                comboBox_voci.Items.Add(new VoceComboItem(voce));
            }

            int indiceSelezionato = 0;

            if (!string.IsNullOrEmpty(GestoreEstrazione.VoceSelezionata))
            {
                for (int i = 0; i < comboBox_voci.Items.Count; i++)
                {
                    if (comboBox_voci.Items[i] is VoceComboItem item &&
                        item.Voce.Name == GestoreEstrazione.VoceSelezionata)
                    {
                        indiceSelezionato = i;
                        break;
                    }
                }
            }

            comboBox_voci.SelectedIndex = indiceSelezionato;
        }

        private string? VoceSelezionataCorrente()
        {
            if (comboBox_voci.SelectedItem is VoceComboItem item)
            {
                return item.Voce.Name;
            }

            return null;
        }

        private void checkBox_muto_CheckedChanged(object sender, EventArgs e)
        {
            AggiornaStatoControlli();

            if (checkBox_muto.Checked)
            {
                GestoreEstrazione.FermaProvaVoce();
            }
        }

        private void AggiornaStatoControlli()
        {
            bool vociDisponibili = GestoreEstrazione.ElencoVociItaliane().Count > 0;

            comboBox_voci.Enabled = !checkBox_muto.Checked && vociDisponibili;
            button_provaVoce.Enabled = !checkBox_muto.Checked && vociDisponibili;
        }

        private void button_provaVoce_Click(object sender, EventArgs e)
        {
            GestoreEstrazione.ProvaVoce(VoceSelezionataCorrente());
        }

        // L'eterno riposo è sempre attivo: se si tenta di toglierne la spunta,
        // viene subito ripristinata.
        private void checkBox_preghiera_CheckedChanged(object sender, EventArgs e)
        {
            if (_aggiornandoPreghiere)
            {
                return;
            }

            if (!checkBox_eternoRiposo.Checked)
            {
                _aggiornandoPreghiere = true;
                try
                {
                    checkBox_eternoRiposo.Checked = true;
                }
                finally
                {
                    _aggiornandoPreghiere = false;
                }
            }
        }

        private void button_ok_Click(object sender, EventArgs e)
        {
            GestoreEstrazione.FermaProvaVoce();

            GestoreEstrazione.ImpostaPreghiere(
                true,
                checkBox_sangue.Checked,
                checkBox_gesuMaria.Checked);

            switch (_comboStileScene.SelectedIndex)
            {
                case 0: ImpostazioniScene.ImpostaCasuale(); break;
                case 1: ImpostazioniScene.Imposta(OrigineScena.ChatGPT); break;
                case 3: ImpostazioniScene.Imposta(OrigineScena.Gemini); break;
                default: ImpostazioniScene.Imposta(OrigineScena.Claude); break;
            }

            GestoreEstrazione.ImpostaMuto(checkBox_muto.Checked);
            GestoreEstrazione.ImpostaVoce(checkBox_muto.Checked ? GestoreEstrazione.VoceSelezionata : VoceSelezionataCorrente());

            DialogResult = DialogResult.OK;
            Close();
        }

        private void button_annulla_Click(object sender, EventArgs e)
        {
            GestoreEstrazione.FermaProvaVoce();

            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void FormImpostazioniVoce_FormClosing(object sender, FormClosingEventArgs e)
        {
            GestoreEstrazione.FermaProvaVoce();
        }

        // Stessa identica funzione del bottone "Reset" di FormESTRATTI
        // (e del bottone "COMPLETATO" di FormESTRAI): chiede conferma e,
        // se confermato, azzera l'estrazione tramite il metodo condiviso
        // di GestoreEstrazione.
        private void button_resetta_Click(object sender, EventArgs e)
        {
            if (!GestoreEstrazione.RichiediResetConConferma(this))
            {
                return;
            }

            ResetEseguito?.Invoke(this, EventArgs.Empty);
        }
    }
}
