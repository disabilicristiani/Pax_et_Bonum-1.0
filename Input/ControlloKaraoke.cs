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
using System.Windows.Forms;

namespace Input
{
    // =============================================================
    // RIQUADRO "KARAOKE" DELLE PREGHIERE DEL ROSARIO
    // =============================================================
    //
    // Mostra il testo della preghiera che la voce sta recitando, nello
    // stesso stile delle fasce blu del Suffraga. Le parole già dette
    // sono in oro, la parola che la voce sta pronunciando è evidenziata,
    // quelle ancora da dire sono azzurro chiaro. Il testo scorre da solo
    // per tenere sempre in vista la riga corrente.
    // I ritorni a capo del testo (versi, strofe) sono rispettati.
    // =============================================================
    public sealed class ControlloKaraoke : Control
    {
        private sealed class Parola
        {
            public string Testo = "";
            public int Indice;
            public int Inizio;
            public int RigaIndice;
            public int X;
            public int Larghezza;
        }

        private sealed class Riga
        {
            public readonly List<Parola> Parole = new List<Parola>();
            public int Larghezza;
        }

        private const TextFormatFlags FlagTesto =
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
            TextFormatFlags.SingleLine | TextFormatFlags.Left | TextFormatFlags.Top;

        private static readonly Color ColoreSfondo = Color.FromArgb(25, 55, 109);
        private static readonly Color ColoreLetto = Color.FromArgb(255, 214, 102);
        private static readonly Color ColoreCorrente = Color.White;
        private static readonly Color ColoreEvidenza = Color.FromArgb(52, 96, 168);
        private static readonly Color ColoreDaLeggere = Color.FromArgb(176, 196, 232);

        private readonly List<Riga> _righe = new List<Riga>();
        private readonly List<Parola> _parole = new List<Parola>();
        private readonly System.Windows.Forms.Timer _timerScorrimento;

        private string _testo = "";
        private int _parolaCorrente = -1;
        private int _altezzaRiga = 20;
        private float _scorrimento;
        private float _scorrimentoObiettivo;

        public ControlloKaraoke()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = ColoreSfondo;
            TabStop = false;

            _timerScorrimento = new System.Windows.Forms.Timer { Interval = 30 };
            _timerScorrimento.Tick += (s, e) =>
            {
                float differenza = _scorrimentoObiettivo - _scorrimento;

                if (Math.Abs(differenza) < 0.01F)
                {
                    _scorrimento = _scorrimentoObiettivo;
                    _timerScorrimento.Stop();
                }
                else
                {
                    _scorrimento += differenza * 0.25F;
                }

                Invalidate();
            };
        }

        // Altezza di una riga di testo per il font indicato (con un po' di interlinea).
        public static int AltezzaRiga(Font font) => (int)Math.Ceiling(font.Height * 1.15);

        // Altezza complessiva del riquadro per un certo numero di righe visibili.
        public static int AltezzaPerRighe(Font font, int righe) =>
            righe * AltezzaRiga(font) + 2 * Math.Max(4, font.Height / 4);

        // Nuovo testo: riparte da capo. Con tuttoLetto il testo appare già
        // tutto "letto" (usato per i momenti di silenzio e meditazione).
        public void ImpostaTesto(string testo, bool tuttoLetto = false)
        {
            _testo = (testo ?? "").Replace("\r", "");
            Impagina();

            _parolaCorrente = tuttoLetto ? _parole.Count : -1;
            _scorrimento = 0F;
            _scorrimentoObiettivo = 0F;
            _timerScorrimento.Stop();
            Invalidate();
        }

        public void Pulisci()
        {
            ImpostaTesto("");
        }

        // La voce sta pronunciando la parola che si trova alla posizione
        // (indice di carattere) indicata.
        public void ImpostaParola(int posizioneCarattere)
        {
            if (_parole.Count == 0)
            {
                return;
            }

            int indice = 0;

            for (int i = 0; i < _parole.Count; i++)
            {
                if (_parole[i].Inizio <= posizioneCarattere)
                {
                    indice = i;
                }
                else
                {
                    break;
                }
            }

            _parolaCorrente = indice;
            AggiornaObiettivoScorrimento();
            Invalidate();
        }

        // La voce ha finito: tutto il testo risulta letto.
        public void Completato()
        {
            if (_parole.Count == 0)
            {
                return;
            }

            _parolaCorrente = _parole.Count;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Impagina();
            AggiornaObiettivoScorrimento();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            Impagina();
            AggiornaObiettivoScorrimento();
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timerScorrimento.Stop();
                _timerScorrimento.Dispose();
            }

            base.Dispose(disposing);
        }

        private int Misura(string testo)
        {
            return TextRenderer.MeasureText(
                testo, Font, new Size(int.MaxValue, int.MaxValue), FlagTesto).Width;
        }

        private int MargineOrizzontale => (int)(Font.Height * 0.6);

        private int PaddingVerticale => Math.Max(4, Font.Height / 4);

        // Dispone le parole sulle righe (a capo automatico, ritorni a capo
        // del testo rispettati) e ricorda posizione e larghezza di ognuna.
        private void Impagina()
        {
            _righe.Clear();
            _parole.Clear();

            if (ClientSize.Width <= 0 || string.IsNullOrEmpty(_testo))
            {
                return;
            }

            _altezzaRiga = AltezzaRiga(Font);

            int larghezzaUtile = Math.Max(20, ClientSize.Width - 2 * MargineOrizzontale);
            int larghezzaSpazio = Math.Max(2, Misura("a a") - Misura("aa"));
            int posizioneBase = 0;

            foreach (string paragrafo in _testo.Split('\n'))
            {
                var riga = new Riga();
                int x = 0;
                int i = 0;

                while (i < paragrafo.Length)
                {
                    if (paragrafo[i] == ' ')
                    {
                        i++;
                        continue;
                    }

                    int j = i;

                    while (j < paragrafo.Length && paragrafo[j] != ' ')
                    {
                        j++;
                    }

                    string testoParola = paragrafo.Substring(i, j - i);
                    int larghezza = Misura(testoParola);

                    if (riga.Parole.Count > 0 && x + larghezzaSpazio + larghezza > larghezzaUtile)
                    {
                        riga.Larghezza = x;
                        _righe.Add(riga);
                        riga = new Riga();
                        x = 0;
                    }

                    if (riga.Parole.Count > 0)
                    {
                        x += larghezzaSpazio;
                    }

                    var parola = new Parola
                    {
                        Testo = testoParola,
                        Indice = _parole.Count,
                        Inizio = posizioneBase + i,
                        RigaIndice = _righe.Count,
                        X = x,
                        Larghezza = larghezza
                    };

                    x += larghezza;
                    riga.Parole.Add(parola);
                    _parole.Add(parola);
                    i = j;
                }

                riga.Larghezza = x;
                _righe.Add(riga);
                posizioneBase += paragrafo.Length + 1;
            }
        }

        // Tiene la riga corrente in vista, con un paio di righe già dette sopra.
        private void AggiornaObiettivoScorrimento()
        {
            if (_parolaCorrente < 0 || _parolaCorrente >= _parole.Count || _altezzaRiga <= 0)
            {
                return;
            }

            int righeVisibili = Math.Max(1, (ClientSize.Height - 2 * PaddingVerticale) / _altezzaRiga);
            int scorrimentoMassimo = Math.Max(0, _righe.Count - righeVisibili);
            int rigaCorrente = _parole[_parolaCorrente].RigaIndice;

            _scorrimentoObiettivo = Math.Min(scorrimentoMassimo, Math.Max(0, rigaCorrente - 2));

            if (Math.Abs(_scorrimentoObiettivo - _scorrimento) > 0.01F)
            {
                _timerScorrimento.Start();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(ColoreSfondo);

            if (_righe.Count == 0)
            {
                return;
            }

            float y0 = PaddingVerticale - _scorrimento * _altezzaRiga;

            for (int r = 0; r < _righe.Count; r++)
            {
                float y = y0 + r * _altezzaRiga;

                if (y + _altezzaRiga < 0 || y > ClientSize.Height)
                {
                    continue;
                }

                Riga riga = _righe[r];
                int xInizio = (ClientSize.Width - riga.Larghezza) / 2;

                foreach (Parola parola in riga.Parole)
                {
                    Color colore;
                    Color sfondo = ColoreSfondo;
                    int x = xInizio + parola.X;

                    if (parola.Indice < _parolaCorrente)
                    {
                        colore = ColoreLetto;
                    }
                    else if (parola.Indice == _parolaCorrente)
                    {
                        colore = ColoreCorrente;
                        sfondo = ColoreEvidenza;

                        using var pennello = new SolidBrush(ColoreEvidenza);
                        g.FillRectangle(pennello, x - 3, (int)y, parola.Larghezza + 6, _altezzaRiga);
                    }
                    else
                    {
                        colore = ColoreDaLeggere;
                    }

                    TextRenderer.DrawText(g, parola.Testo, Font, new Point(x, (int)y), colore, sfondo, FlagTesto);
                }
            }

            // Dissolvenza ai bordi quando il testo continua sopra o sotto.
            int dissolvenza = Math.Max(4, _altezzaRiga / 2);

            if (_scorrimento > 0.05F)
            {
                using var pennello = new LinearGradientBrush(
                    new Rectangle(0, 0, ClientSize.Width, dissolvenza + 1),
                    Color.FromArgb(255, ColoreSfondo), Color.FromArgb(0, ColoreSfondo), 90F);
                g.FillRectangle(pennello, 0, 0, ClientSize.Width, dissolvenza);
            }

            if (y0 + _righe.Count * _altezzaRiga > ClientSize.Height + 2)
            {
                using var pennello = new LinearGradientBrush(
                    new Rectangle(0, ClientSize.Height - dissolvenza - 1, ClientSize.Width, dissolvenza + 1),
                    Color.FromArgb(0, ColoreSfondo), Color.FromArgb(255, ColoreSfondo), 90F);
                g.FillRectangle(pennello, 0, ClientSize.Height - dissolvenza, ClientSize.Width, dissolvenza);
            }
        }
    }
}
