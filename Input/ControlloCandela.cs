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

namespace Listbox
{
    // =============================================================
    // LUMINO VOTIVO ANIMATO
    // =============================================================
    //
    // Piccolo richiamo devozionale (un lumino acceso per le anime del
    // Purgatorio) mostrato accanto alla griglia dei numeri quando la
    // finestra è massimizzata e c'è spazio libero a lato.
    //
    // È interamente VETTORIALE: non carica nessuna immagine, ma
    // disegna cera, stoppino e fiamma con GraphicsPath/Bézier e
    // pennelli sfumati (System.Drawing), esattamente come già fa
    // panel_numeri per le celle dei numeri. Essendo vettoriale, resta
    // nitido a qualunque dimensione/DPI.
    //
    // Il "tremolio" della fiamma non è un loop che si ripete: ad ogni
    // tick del Timer interno viene scelto un piccolo bersaglio casuale
    // (quanto la fiamma si inclina, quanto si allunga) e il valore
    // attuale gli si avvicina gradualmente (interpolazione lineare).
    // Il risultato è un movimento morbido e mai identico a se stesso,
    // molto più naturale di un'animazione ciclica.
    public sealed class ControlloCandela : Panel
    {
        // Fasi della "vita" della fiamma: normalmente resta sempre su
        // Accesa; Spegni() la fa passare attraverso le altre fasi in
        // sequenza, per poi tornare da sola su Accesa.
        private enum FaseCandela
        {
            Accesa,
            Spegnimento,
            Spenta,
            Riaccensione
        }

        // Una singola "sbuffata" di fumo: sale, si allarga (si dirada
        // nell'aria) e svanisce. Coordinate relative al centro/base
        // della fiamma.
        private struct ParticellaFumo
        {
            public float X;
            public float Y;
            public float Alpha;
            public float Raggio;
            public float VelocitaX;
        }

        private readonly System.Windows.Forms.Timer _timer;
        private readonly Random _rng = new Random();
        private readonly List<ParticellaFumo> _fumo = new List<ParticellaFumo>();

        private float _oscillazioneAttuale;
        private float _oscillazioneBersaglio;
        private float _altezzaAttuale = 1F;
        private float _altezzaBersaglio = 1F;
        private int _tickAlProssimoBersaglio;

        private FaseCandela _fase = FaseCandela.Accesa;
        private float _intensitaFiamma = 1F; // 0 = spenta, 1 = piena fiamma
        private int _tickFase;
        private int _tickProssimoFumo;

        // Condizione da verificare prima di riaccendere automaticamente
        // la fiamma dopo che il fumo si è dissolto (es. "c'è almeno un
        // numero suffragato?"). Se non impostata, la riaccensione è
        // sempre consentita. Viene ricontrollata a ogni tick finché non
        // diventa vera: così, se dopo un reset l'utente estrae un nuovo
        // numero, la candela si riaccende da sola al tick successivo.
        public Func<bool> CondizioneRiaccensioneConsentita { get; set; }

        public ControlloCandela()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor,
                true);

            BackColor = Color.Transparent;

            _timer = new System.Windows.Forms.Timer { Interval = 45 };
            _timer.Tick += (s, e) =>
            {
                AggiornaFlicker();
                Invalidate();
            };
        }

        public void AvviaAnimazione()
        {
            if (!_timer.Enabled)
            {
                _timer.Start();
            }
        }

        public void FermaAnimazione()
        {
            _timer.Stop();
        }

        // Avvia la sequenza di spegnimento: la fiamma si accorcia e
        // sfuma rapidamente mentre sale un filo di fumo; dopo che il
        // fumo si è diradato, la fiamma si riaccende da sola. Se la
        // candela è già spenta/in fase di spegnimento, non fa nulla
        // (evita di "accavallare" due spegnimenti se si clicca Reset
        // più volte di fila).
        public void Spegni()
        {
            if (_fase == FaseCandela.Accesa)
            {
                _fase = FaseCandela.Spegnimento;
                _tickFase = 0;
                _tickProssimoFumo = 0;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
            }

            base.Dispose(disposing);
        }

        // Sceglie ogni tot tick un nuovo "bersaglio" casuale per
        // inclinazione e altezza della fiamma, e fa avvicinare
        // gradualmente il valore attuale a quel bersaglio: così il
        // movimento non scatta mai bruscamente da un frame all'altro.
        private void AggiornaFlicker()
        {
            _tickAlProssimoBersaglio--;

            if (_tickAlProssimoBersaglio <= 0)
            {
                _oscillazioneBersaglio = (float)(_rng.NextDouble() * 2 - 1);
                _altezzaBersaglio = 0.85F + (float)_rng.NextDouble() * 0.3F;
                _tickAlProssimoBersaglio = _rng.Next(4, 12);
            }

            const float velocitaInseguimento = 0.18F;
            _oscillazioneAttuale += (_oscillazioneBersaglio - _oscillazioneAttuale) * velocitaInseguimento;
            _altezzaAttuale += (_altezzaBersaglio - _altezzaAttuale) * velocitaInseguimento;

            AggiornaFase();
            AggiornaParticelleFumo();
        }

        // Fa avanzare la fiamma attraverso le fasi Spegnimento → Spenta
        // → Riaccensione → Accesa, e decide quando far nascere nuove
        // particelle di fumo durante ciascuna fase.
        private void AggiornaFase()
        {
            _tickFase++;

            switch (_fase)
            {
                case FaseCandela.Spegnimento:
                    // La fiamma si accorcia e sfuma in circa mezzo
                    // secondo (0.12 al tick, tick da 45ms).
                    _intensitaFiamma = Math.Max(0F, _intensitaFiamma - 0.12F);

                    GeneraFumoOgniTanto(minimoTick: 3, massimoTick: 6);

                    if (_intensitaFiamma <= 0F)
                    {
                        _fase = FaseCandela.Spenta;
                        _tickFase = 0;
                    }
                    break;

                case FaseCandela.Spenta:
                    // Il fumo continua a salire, sempre più rado, per
                    // circa un secondo e mezzo dopo lo spegnimento.
                    if (_tickFase < 32)
                    {
                        GeneraFumoOgniTanto(minimoTick: 6, massimoTick: 12);
                    }
                    else if (_fumo.Count == 0)
                    {
                        // Il fumo si è del tutto dissolto: la candela si
                        // riaccende solo se la condizione lo consente
                        // (es. c'è almeno un numero suffragato). In caso
                        // contrario resta spenta, e la condizione viene
                        // ricontrollata al tick successivo.
                        bool puoRiaccendersi = CondizioneRiaccensioneConsentita == null
                            || CondizioneRiaccensioneConsentita();

                        if (puoRiaccendersi)
                        {
                            _fase = FaseCandela.Riaccensione;
                            _tickFase = 0;
                        }
                    }
                    break;

                case FaseCandela.Riaccensione:
                    // La fiamma ricresce dolcemente dal nulla.
                    _intensitaFiamma = Math.Min(1F, _intensitaFiamma + 0.08F);

                    if (_intensitaFiamma >= 1F)
                    {
                        _fase = FaseCandela.Accesa;
                    }
                    break;

                case FaseCandela.Accesa:
                default:
                    break;
            }
        }

        private void GeneraFumoOgniTanto(int minimoTick, int massimoTick)
        {
            if (_tickProssimoFumo <= 0)
            {
                _fumo.Add(new ParticellaFumo
                {
                    X = (float)(_rng.NextDouble() * 2 - 1), // piccolo scarto iniziale
                    Y = 0F,
                    // Alpha e raggio leggermente aumentati rispetto
                    // all'originale: sullo sfondo nero della finestra il
                    // fumo risultava quasi invisibile sia da spenta che
                    // da accesa. Restiamo comunque su un grigio chiaro
                    // discreto, non un bianco acceso.
                    Alpha = 120F + (float)_rng.NextDouble() * 35F,
                    Raggio = 3F + (float)_rng.NextDouble() * 1.8F,
                    VelocitaX = (float)(_rng.NextDouble() * 2 - 1) * 0.35F
                });

                _tickProssimoFumo = _rng.Next(minimoTick, massimoTick);
            }
            else
            {
                _tickProssimoFumo--;
            }
        }

        // Ogni particella sale, si allarga (il fumo si dirada
        // nell'aria) e svanisce; quando è del tutto trasparente viene
        // rimossa dalla lista.
        private void AggiornaParticelleFumo()
        {
            for (int i = _fumo.Count - 1; i >= 0; i--)
            {
                ParticellaFumo p = _fumo[i];

                p.Y -= 1.1F;
                p.X += p.VelocitaX + (float)(_rng.NextDouble() * 0.6 - 0.3);
                p.Raggio += 0.18F;
                p.Alpha -= 3.2F;

                if (p.Alpha <= 0F)
                {
                    _fumo.RemoveAt(i);
                }
                else
                {
                    _fumo[i] = p;
                }
            }
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            // Il pannello resta trasparente: non riempiamo lo sfondo,
            // così si vede lo sfondo nero della finestra sottostante.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float larghezza = Width;
            float altezza = Height;

            if (larghezza <= 1 || altezza <= 1)
            {
                return;
            }

            float larghezzaCandela = Math.Min(larghezza * 0.34F, 48F);
            float altezzaCandela = altezza * 0.40F;
            float xCandela = (larghezza - larghezzaCandela) / 2F;
            float yCandela = altezza * 0.52F;
            float xCentro = larghezza / 2F;

            DisegnaBase(g, larghezza, altezza, larghezzaCandela);
            DisegnaCorpoCandela(g, xCandela, yCandela, larghezzaCandela, altezzaCandela);
            DisegnaCroceDorata(g, xCentro, yCandela, larghezzaCandela, altezzaCandela);

            float yCimaCandela = yCandela;

            DisegnaBagliore(g, xCentro, yCimaCandela - 4F);
            DisegnaStoppino(g, xCentro, yCimaCandela);
            DisegnaFiamma(g, xCentro, yCimaCandela - 3F);
            DisegnaFumo(g, xCentro, yCimaCandela - 3F);
        }

        private static void DisegnaBase(Graphics g, float larghezza, float altezza, float larghezzaCandela)
        {
            float larghezzaBase = larghezzaCandela * 1.8F;
            float altezzaBase = Math.Max(6F, altezza * 0.03F);
            float xBase = (larghezza - larghezzaBase) / 2F;
            float yBase = altezza * 0.93F;

            using var pennelloBase = new LinearGradientBrush(
                new RectangleF(xBase, yBase, larghezzaBase, altezzaBase),
                Color.FromArgb(215, 180, 115),
                Color.FromArgb(140, 105, 55),
                LinearGradientMode.Horizontal);

            g.FillEllipse(pennelloBase, xBase, yBase, larghezzaBase, altezzaBase);

            using var pennaBase = new Pen(Color.FromArgb(90, 65, 30), 1F);
            g.DrawEllipse(pennaBase, xBase, yBase, larghezzaBase, altezzaBase);
        }

        private static void DisegnaCorpoCandela(Graphics g, float x, float y, float larghezza, float altezza)
        {
            float raggio = Math.Min(larghezza * 0.16F, 6F);

            using var percorso = new GraphicsPath();
            percorso.AddArc(x, y, raggio * 2, raggio * 2, 180, 90);
            percorso.AddArc(x + larghezza - raggio * 2, y, raggio * 2, raggio * 2, 270, 90);
            percorso.AddLine(x + larghezza, y + raggio, x + larghezza, y + altezza);
            percorso.AddLine(x + larghezza, y + altezza, x, y + altezza);
            percorso.CloseFigure();

            using var pennelloCera = new LinearGradientBrush(
                new RectangleF(x, y, larghezza, altezza),
                Color.FromArgb(255, 250, 235),
                Color.FromArgb(222, 205, 170),
                LinearGradientMode.Horizontal);

            g.FillPath(pennelloCera, percorso);

            using var pennaBordo = new Pen(Color.FromArgb(190, 175, 140), 1F);
            g.DrawPath(pennaBordo, percorso);

            // Sottile riflesso verticale, per dare volume alla cera.
            using var pennaLuce = new Pen(Color.FromArgb(90, 255, 255, 255), Math.Max(1F, larghezza * 0.14F));
            g.DrawLine(
                pennaLuce,
                x + larghezza * 0.28F, y + altezza * 0.10F,
                x + larghezza * 0.28F, y + altezza * 0.90F);
        }

        // Piccola croce dorata "impressa" sulla cera, come si vede
        // spesso sui ceri votivi/devozionali. È una croce latina
        // (braccio orizzontale spostato verso l'alto rispetto al
        // centro, come una crocifissione, non una croce greca
        // simmetrica), costruita semplicemente sovrapponendo due
        // rettangoli in un unico GraphicsPath e riempiendola con un
        // gradiente oro tenue più un sottile bordo scuro, per farla
        // leggere in rilievo sulla cera chiara senza "gridare".
        private static void DisegnaCroceDorata(Graphics g, float xCentro, float yCandela, float larghezzaCandela, float altezzaCandela)
        {
            float larghezzaBraccio = larghezzaCandela * 0.46F;
            float altezzaBraccioVert = altezzaCandela * 0.32F;
            float spessore = Math.Max(2F, larghezzaCandela * 0.11F);

            float sopraIntersezione = altezzaBraccioVert * 0.32F;
            float sottoIntersezione = altezzaBraccioVert * 0.68F;

            // Posizionata in cima al corpo della candela (sotto lo
            // stoppino/fiamma), lasciando un piccolo margine rispetto
            // al bordo superiore della cera: yCandela è il bordo top
            // della candela, quindi il punto d'intersezione della
            // croce sta a "margine + braccio superiore" da lì.
            float margineSuperiore = altezzaCandela * 0.20F;
            float yIntersezione = yCandela + margineSuperiore + sopraIntersezione;

            RectangleF braccioVerticale = new RectangleF(
                xCentro - spessore / 2F,
                yIntersezione - sopraIntersezione,
                spessore,
                sopraIntersezione + sottoIntersezione);

            RectangleF braccioOrizzontale = new RectangleF(
                xCentro - larghezzaBraccio / 2F,
                yIntersezione - spessore / 2F,
                larghezzaBraccio,
                spessore);

            using var percorso = new GraphicsPath();
            percorso.AddRectangle(braccioVerticale);
            percorso.AddRectangle(braccioOrizzontale);

            using var pennelloCroce = new LinearGradientBrush(
                new RectangleF(
                    xCentro - larghezzaBraccio / 2F,
                    yIntersezione - sopraIntersezione,
                    larghezzaBraccio,
                    sopraIntersezione + sottoIntersezione),
                Color.FromArgb(235, 245, 205, 110),
                Color.FromArgb(235, 175, 125, 40),
                LinearGradientMode.Vertical);

            g.FillPath(pennelloCroce, percorso);

            using var pennaCroce = new Pen(Color.FromArgb(120, 130, 85, 25), 0.8F);
            g.DrawPath(pennaCroce, percorso);
        }

        private void DisegnaStoppino(Graphics g, float xCentro, float yCima)
        {
            using var pennaStoppino = new Pen(Color.FromArgb(70, 55, 40), 2F)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };

            g.DrawLine(
                pennaStoppino,
                xCentro, yCima,
                xCentro + _oscillazioneAttuale * 1.2F, yCima - 7F);
        }

        private void DisegnaBagliore(Graphics g, float xCentro, float yBase)
        {
            if (_intensitaFiamma <= 0.02F)
            {
                return;
            }

            float raggio = 26F * _altezzaAttuale * _intensitaFiamma;

            using var percorso = new GraphicsPath();
            percorso.AddEllipse(xCentro - raggio, yBase - raggio * 1.1F, raggio * 2, raggio * 2.2F);

            int alphaBagliore = (int)(80 * _intensitaFiamma);

            using var pennelloBagliore = new PathGradientBrush(percorso)
            {
                CenterColor = Color.FromArgb(alphaBagliore, 255, 214, 120),
                SurroundColors = new[] { Color.FromArgb(0, 255, 214, 120) }
            };

            g.FillPath(pennelloBagliore, percorso);
        }

        // Disegna la fiamma come due "gocce" sovrapposte (una più
        // grande arancio/rossa, una più piccola giallo/bianca al
        // centro, come il nucleo più caldo), entrambe costruite con
        // curve di Bézier. 'sway' inclina la punta lateralmente e
        // '_altezzaAttuale' allunga/accorcia la fiamma: sono questi due
        // valori, aggiornati dal Timer, a dare l'effetto di tremolio.
        private void DisegnaFiamma(Graphics g, float xCentro, float yBase)
        {
            if (_intensitaFiamma <= 0.02F)
            {
                return;
            }

            float altezzaFiamma = 24F * _altezzaAttuale * _intensitaFiamma;
            float sway = _oscillazioneAttuale * 4F;

            // Verso la fine dello spegnimento/all'inizio della
            // riaccensione la fiamma non solo si accorcia ma sfuma
            // anche nell'opacità, per un'estinzione più morbida.
            int alphaFiamma = (int)(255 * Math.Min(1F, _intensitaFiamma * 2F));

            DisegnaGocciaFiamma(
                g, xCentro, yBase,
                larghezza: 12F, altezza: altezzaFiamma, sway: sway,
                pennello: new LinearGradientBrush(
                    new RectangleF(xCentro - 12F, yBase - Math.Max(altezzaFiamma, 0.1F), 24F, Math.Max(altezzaFiamma, 0.1F)),
                    Color.FromArgb(alphaFiamma, 255, 140, 40),
                    Color.FromArgb(alphaFiamma, 255, 225, 120),
                    LinearGradientMode.Vertical));

            DisegnaGocciaFiamma(
                g, xCentro, yBase,
                larghezza: 6F, altezza: altezzaFiamma * 0.55F, sway: sway * 0.6F,
                pennello: new SolidBrush(Color.FromArgb(alphaFiamma, 255, 245, 200)));
        }

        // Disegna ogni particella di fumo come una piccola nuvola
        // sfumata (gradiente radiale grigio → trasparente, la stessa
        // tecnica usata per il bagliore della fiamma): salendo si
        // allarga e svanisce, dando l'idea di dissolversi nell'aria.
        private void DisegnaFumo(Graphics g, float xCentro, float yBase)
        {
            foreach (ParticellaFumo p in _fumo)
            {
                float x = xCentro + p.X;
                float y = yBase + p.Y;
                float raggio = p.Raggio;

                using var percorso = new GraphicsPath();
                percorso.AddEllipse(x - raggio, y - raggio, raggio * 2, raggio * 2);

                int alpha = (int)Math.Max(0F, Math.Min(255F, p.Alpha));

                // Grigio leggermente più chiaro del precedente (200,200,205):
                // sullo sfondo nero della finestra dà più contrasto al
                // fumo restando comunque un grigio "da candela", non bianco.
                using var pennelloFumo = new PathGradientBrush(percorso)
                {
                    CenterColor = Color.FromArgb(alpha, 220, 220, 224),
                    SurroundColors = new[] { Color.FromArgb(0, 220, 220, 224) }
                };

                g.FillPath(pennelloFumo, percorso);
            }
        }

        private static void DisegnaGocciaFiamma(
            Graphics g, float xCentro, float yBase,
            float larghezza, float altezza, float sway,
            Brush pennello)
        {
            using (pennello)
            {
                using var percorso = new GraphicsPath();

                PointF base1 = new PointF(xCentro - larghezza / 2F, yBase);
                PointF base2 = new PointF(xCentro + larghezza / 2F, yBase);
                PointF punta = new PointF(xCentro + sway, yBase - altezza);

                percorso.AddBezier(
                    base1,
                    new PointF(xCentro - larghezza * 0.9F, yBase - altezza * 0.55F),
                    new PointF(xCentro - larghezza * 0.25F + sway * 0.5F, yBase - altezza * 0.85F),
                    punta);

                percorso.AddBezier(
                    punta,
                    new PointF(xCentro + larghezza * 0.25F + sway * 0.5F, yBase - altezza * 0.85F),
                    new PointF(xCentro + larghezza * 0.9F, yBase - altezza * 0.55F),
                    base2);

                percorso.CloseFigure();

                g.FillPath(pennello, percorso);
            }
        }
    }
}
