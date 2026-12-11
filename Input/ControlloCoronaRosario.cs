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
using System.Linq;
using System.Windows.Forms;

namespace Input
{
    // Colore della corona, secondo i Misteri del giorno.
    public enum ColoreCorona
    {
        Rossa,      // Misteri dolorosi
        Bianca,     // Misteri gaudiosi
        Dorata,     // Misteri gloriosi
        Verde       // Misteri luminosi
    }

    // =============================================================
    // CORONA DEL ROSARIO (controllo interamente vettoriale)
    // =============================================================
    //
    // Disegna una corona del Rosario: crocifisso, grano grosso e tre
    // grani piccoli sul "gambo", medaglia a metà e anello con 5 poste
    // (un grano grosso + 10 grani piccoli ciascuna).
    //
    // All'inizio la corona è tutta "spenta", di un grigio neutro uguale
    // per tutti i Misteri. Man mano che la recita avanza, ogni grano
    // raggiunto si accende con una breve dissolvenza dal grigio al
    // colore del Mistero del giorno (rosso, bianco, oro, verde) e resta
    // acceso; il grano in cui ci si trova ora brilla con un alone che
    // pulsa. Le posizioni sono quelle definite in RosarioPlayer
    // (PosCrocifisso, PosGranoGrosso, ..., PosAnello).
    // =============================================================
    public sealed class ControlloCoronaRosario : Control
    {
        // Durata della dissolvenza grigio -> colore di un grano appena raggiunto.
        private const int DurataAccensioneMs = 900;
        private const int IntervalloTimerMs = 40;

        private readonly System.Windows.Forms.Timer _timer;

        // Grano -> avanzamento dell'accensione (0 = grigio, 1 = colore pieno).
        // Un grano presente nel dizionario è stato raggiunto almeno una volta.
        private readonly Dictionary<int, float> _accensione = new Dictionary<int, float>();

        private int _posizioneCorrente = -1;
        private float _fase;
        private ColoreCorona _colore = ColoreCorona.Dorata;

        // Grigio della corona "spenta" (identico per tutti i Misteri).
        private static readonly Color GrigioChiaro = Color.FromArgb(150, 150, 164);
        private static readonly Color GrigioScuro = Color.FromArgb(70, 70, 84);
        private static readonly Color GrigioBordo = Color.FromArgb(38, 38, 48);

        public ControlloCoronaRosario()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            // Stesso nero dello sfondo della finestra, opaco: niente sfarfallio.
            BackColor = Color.Black;
            TabStop = false;

            _timer = new System.Windows.Forms.Timer { Interval = IntervalloTimerMs };
            _timer.Tick += (s, e) =>
            {
                _fase += 0.12F;

                if (_fase > 1000F)
                {
                    _fase = 0F;
                }

                // Fa avanzare la dissolvenza dei grani che si stanno accendendo.
                float incremento = (float)IntervalloTimerMs / DurataAccensioneMs;

                foreach (int posizione in _accensione.Keys.ToList())
                {
                    float valore = _accensione[posizione];

                    if (valore < 1F)
                    {
                        _accensione[posizione] = Math.Min(1F, valore + incremento);
                    }
                }

                Invalidate();
            };
        }

        // Avvia/ferma l'animazione dell'alone (solo mentre il controllo è visibile).
        public void Avvia() => _timer.Start();

        public void Ferma() => _timer.Stop();

        public void ImpostaColore(ColoreCorona colore)
        {
            _colore = colore;
            Invalidate();
        }

        // Spegne tutti i grani (nuovo Rosario): la corona torna tutta grigia.
        public void Azzera()
        {
            _accensione.Clear();
            _posizioneCorrente = -1;
            Invalidate();
        }

        // Il grano indicato diventa quello "corrente" e inizia ad accendersi;
        // i precedenti restano accesi del colore del Mistero.
        public void ImpostaPosizione(int posizione)
        {
            if (posizione == _posizioneCorrente)
            {
                return;
            }

            // Il grano che si lascia (e ogni altro già raggiunto) completa
            // subito l'accensione, così non resta mai "a metà".
            foreach (int chiave in _accensione.Keys.ToList())
            {
                _accensione[chiave] = 1F;
            }

            _posizioneCorrente = posizione;

            if (posizione >= 0 && !_accensione.ContainsKey(posizione))
            {
                // Se l'animazione è ferma (corona nascosta) il grano si
                // accende subito, senza dissolvenza.
                _accensione[posizione] = _timer.Enabled ? 0F : 1F;
            }

            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
            }

            base.Dispose(disposing);
        }

        // ---------------------------------------------------------
        // DISEGNO
        // ---------------------------------------------------------

        private enum Stato
        {
            Spento,
            Percorso,
            Corrente
        }

        private Stato StatoDi(int posizione)
        {
            if (posizione == _posizioneCorrente)
            {
                return Stato.Corrente;
            }

            return _accensione.ContainsKey(posizione) ? Stato.Percorso : Stato.Spento;
        }

        // Avanzamento dell'accensione (0..1) addolcito all'inizio e alla fine.
        private float AccensioneDi(int posizione)
        {
            if (!_accensione.TryGetValue(posizione, out float t))
            {
                return 0F;
            }

            return t * t * (3F - 2F * t);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            float w = ClientSize.Width;
            float h = ClientSize.Height;

            if (w < 40F || h < 80F)
            {
                return;
            }

            float margine = Math.Min(w, h) * 0.05F;

            // L'anello occupa circa il 60% dell'altezza, il gambo il resto.
            float altezzaAnello = h * 0.60F;
            float ry = (altezzaAnello - margine) / 2F;
            float cx = w / 2F;
            float cy = margine + ry;
            float rx = Math.Min(w / 2F - margine * 2F, ry * 0.92F);

            int grani = RosarioPlayer.GraniAnello;                  // 55
            int posti = grani + 1;                                  // + medaglia

            double perimetro = 2.0 * Math.PI * Math.Sqrt((rx * rx + ry * ry) / 2.0);
            float passo = (float)(perimetro / posti);
            float rPiccolo = Math.Max(2.5F, passo * 0.40F);
            float rGrosso = rPiccolo * 1.55F;

            // Medaglia in fondo all'anello.
            PointF medaglia = new PointF(cx, cy + ry);

            // Punti dell'anello: partendo dalla medaglia (in basso) e girando
            // in senso orario sullo schermo.
            PointF PuntoAnello(int k)
            {
                double angolo = Math.PI / 2.0 + (k + 1) * 2.0 * Math.PI / posti;
                return new PointF(
                    cx + rx * (float)Math.Cos(angolo),
                    cy + ry * (float)Math.Sin(angolo));
            }

            // Gambo sotto la medaglia.
            float lunghezzaGambo = h - margine - medaglia.Y;
            PointF PuntoGambo(float frazione) => new PointF(cx, medaglia.Y + lunghezzaGambo * frazione);

            // Dal basso verso l'alto: crocifisso, grano grosso (Padre nostro),
            // tre grani piccoli (fede, speranza, carità) e la medaglia.
            PointF grossoGambo = PuntoGambo(0.50F);
            PointF[] piccoliGambo =
            {
                PuntoGambo(0.36F),   // fede
                PuntoGambo(0.25F),   // speranza
                PuntoGambo(0.14F)    // carità
            };
            PointF centroCrocifisso = PuntoGambo(0.80F);
            float altezzaCrocifisso = lunghezzaGambo * 0.34F;

            // --- Catenella ---
            using (var penna = new Pen(Color.FromArgb(150, 120, 100, 70), Math.Max(1F, rPiccolo * 0.25F)))
            {
                g.DrawEllipse(penna, cx - rx, cy - ry, rx * 2F, ry * 2F);
                g.DrawLine(penna, medaglia, PuntoGambo(0.80F));
            }

            // --- Anello: grani piccoli e grossi ---
            for (int poste = 0; poste < RosarioPlayer.PosteAnello; poste++)
            {
                for (int n = 0; n <= 10; n++)
                {
                    int indiceAnello = poste * 11 + n;
                    int posizione = RosarioPlayer.PosAnello + indiceAnello;
                    bool grosso = n == 0;

                    DisegnaGrano(
                        g,
                        PuntoAnello(indiceAnello),
                        grosso ? rGrosso : rPiccolo,
                        StatoDi(posizione),
                        AccensioneDi(posizione));
                }
            }

            // --- Gambo ---
            DisegnaGrano(g, grossoGambo, rGrosso,
                StatoDi(RosarioPlayer.PosGranoGrosso), AccensioneDi(RosarioPlayer.PosGranoGrosso));

            for (int i = 0; i < piccoliGambo.Length; i++)
            {
                int posizione = RosarioPlayer.PosPiccoliGambo + i;
                DisegnaGrano(g, piccoliGambo[i], rPiccolo, StatoDi(posizione), AccensioneDi(posizione));
            }

            // --- Medaglia ---
            DisegnaMedaglia(g, medaglia, rPiccolo * 2.1F,
                StatoDi(RosarioPlayer.PosMedaglia), AccensioneDi(RosarioPlayer.PosMedaglia));

            // --- Crocifisso ---
            DisegnaCrocifisso(g, centroCrocifisso, altezzaCrocifisso,
                StatoDi(RosarioPlayer.PosCrocifisso), AccensioneDi(RosarioPlayer.PosCrocifisso));
        }

        // Pulsazione dolce 0..1 per l'alone del grano corrente.
        private float Pulsazione => 0.5F + 0.5F * (float)Math.Sin(_fase);

        private void DisegnaAlone(Graphics g, PointF c, float raggioBase, float accensione)
        {
            float raggio = raggioBase * (3.2F + Pulsazione * 1.6F);

            // L'alone cresce insieme all'accensione del grano.
            float intensita = 0.35F + 0.65F * accensione;
            int alfa = (int)((120 + Pulsazione * 90) * intensita);

            using var percorso = new GraphicsPath();
            percorso.AddEllipse(c.X - raggio, c.Y - raggio, raggio * 2F, raggio * 2F);

            ColoriAlone(out int ar, out int ag, out int ab);

            using var pennello = new PathGradientBrush(percorso)
            {
                CenterColor = Color.FromArgb(alfa, ar, ag, ab),
                SurroundColors = new[] { Color.FromArgb(0, ar, ag, ab) }
            };

            g.FillPath(pennello, percorso);
        }

        // Colori (chiaro, scuro, bordo) del grano: spento = grigio neutro uguale
        // per tutti i Misteri; percorso/corrente = colore del Mistero, raggiunto
        // con una dissolvenza dal grigio secondo "accensione" (0..1).
        private void ColoriGrano(Stato stato, float accensione, out Color chiaro, out Color scuro, out Color bordo)
        {
            if (stato == Stato.Spento)
            {
                chiaro = GrigioChiaro;
                scuro = GrigioScuro;
                bordo = GrigioBordo;
                return;
            }

            ColoriTinta(stato, out Color tChiaro, out Color tScuro, out Color tBordo);

            chiaro = Mescola(GrigioChiaro, tChiaro, accensione);
            scuro = Mescola(GrigioScuro, tScuro, accensione);
            bordo = Mescola(GrigioBordo, tBordo, accensione);
        }

        // Colori pieni del Mistero del giorno per un grano percorso o corrente.
        private void ColoriTinta(Stato stato, out Color chiaro, out Color scuro, out Color bordo)
        {
            bool corrente = stato == Stato.Corrente;

            switch (_colore)
            {
                case ColoreCorona.Rossa:
                    if (corrente)
                    {
                        chiaro = Color.FromArgb(255, 205, 190); scuro = Color.FromArgb(255, 96, 80); bordo = Color.FromArgb(255, 170, 150);
                    }
                    else
                    {
                        chiaro = Color.FromArgb(236, 92, 80); scuro = Color.FromArgb(160, 30, 30); bordo = Color.FromArgb(100, 15, 15);
                    }
                    break;

                case ColoreCorona.Bianca:
                    // Bianco perla luminoso, ben distinto dal grigio "spento".
                    if (corrente)
                    {
                        chiaro = Color.FromArgb(255, 255, 255); scuro = Color.FromArgb(214, 226, 255); bordo = Color.FromArgb(255, 255, 255);
                    }
                    else
                    {
                        chiaro = Color.FromArgb(255, 255, 255); scuro = Color.FromArgb(200, 204, 220); bordo = Color.FromArgb(150, 154, 172);
                    }
                    break;

                case ColoreCorona.Verde:
                    if (corrente)
                    {
                        chiaro = Color.FromArgb(225, 255, 228); scuro = Color.FromArgb(110, 230, 140); bordo = Color.FromArgb(190, 255, 200);
                    }
                    else
                    {
                        chiaro = Color.FromArgb(110, 210, 130); scuro = Color.FromArgb(40, 135, 70); bordo = Color.FromArgb(20, 85, 40);
                    }
                    break;

                default: // Dorata
                    if (corrente)
                    {
                        chiaro = Color.FromArgb(255, 250, 215); scuro = Color.FromArgb(247, 196, 76); bordo = Color.FromArgb(255, 226, 140);
                    }
                    else
                    {
                        chiaro = Color.FromArgb(240, 206, 120); scuro = Color.FromArgb(170, 125, 40); bordo = Color.FromArgb(120, 85, 25);
                    }
                    break;
            }
        }

        private static Color Mescola(Color da, Color a, float t)
        {
            t = Math.Max(0F, Math.Min(1F, t));

            return Color.FromArgb(
                da.A + (int)Math.Round((a.A - da.A) * t),
                da.R + (int)Math.Round((a.R - da.R) * t),
                da.G + (int)Math.Round((a.G - da.G) * t),
                da.B + (int)Math.Round((a.B - da.B) * t));
        }

        // Colore dell'alone del grano corrente (centro, bordo trasparente).
        private void ColoriAlone(out int r, out int g, out int b)
        {
            switch (_colore)
            {
                case ColoreCorona.Rossa: r = 255; g = 110; b = 90; break;
                case ColoreCorona.Bianca: r = 225; g = 236; b = 255; break;
                case ColoreCorona.Verde: r = 140; g = 255; b = 170; break;
                default: r = 255; g = 214; b = 110; break;
            }
        }

        private void DisegnaGrano(Graphics g, PointF c, float r, Stato stato, float accensione)
        {
            if (stato == Stato.Corrente)
            {
                DisegnaAlone(g, c, r, accensione);
            }

            ColoriGrano(stato, accensione, out Color chiaro, out Color scuro, out Color bordo);

            using var percorso = new GraphicsPath();
            percorso.AddEllipse(c.X - r, c.Y - r, r * 2F, r * 2F);

            // Riflesso spostato in alto a sinistra: effetto "sfera".
            using (var pennello = new PathGradientBrush(percorso)
            {
                CenterPoint = new PointF(c.X - r * 0.35F, c.Y - r * 0.35F),
                CenterColor = chiaro,
                SurroundColors = new[] { scuro }
            })
            {
                g.FillPath(pennello, percorso);
            }

            using var penna = new Pen(bordo, Math.Max(1F, r * 0.12F));
            g.DrawPath(penna, percorso);
        }

        private void DisegnaMedaglia(Graphics g, PointF c, float r, Stato stato, float accensione)
        {
            if (stato == Stato.Corrente)
            {
                DisegnaAlone(g, c, r * 0.6F, accensione);
            }

            ColoriGrano(stato, accensione, out Color chiaro, out Color scuro, out Color bordo);

            var rettangolo = new RectangleF(c.X - r * 0.8F, c.Y - r, r * 1.6F, r * 2F);

            using var percorso = new GraphicsPath();
            percorso.AddEllipse(rettangolo);

            using (var pennello = new LinearGradientBrush(rettangolo, chiaro, scuro, 60F))
            {
                g.FillPath(pennello, percorso);
            }

            using (var penna = new Pen(bordo, Math.Max(1F, r * 0.08F)))
            {
                g.DrawPath(penna, percorso);
            }

            // Piccola croce incisa al centro.
            using var incisione = new Pen(bordo, Math.Max(1F, r * 0.14F));
            float braccio = r * 0.45F;
            g.DrawLine(incisione, c.X, c.Y - braccio, c.X, c.Y + braccio);
            g.DrawLine(incisione, c.X - braccio * 0.7F, c.Y - braccio * 0.25F, c.X + braccio * 0.7F, c.Y - braccio * 0.25F);
        }

        private void DisegnaCrocifisso(Graphics g, PointF c, float altezza, Stato stato, float accensione)
        {
            if (stato == Stato.Corrente)
            {
                DisegnaAlone(g, c, altezza * 0.22F, accensione);
            }

            ColoriGrano(stato, accensione, out Color chiaro, out Color scuro, out Color bordo);

            float spessore = Math.Max(3F, altezza * 0.15F);
            float larghezzaBraccio = altezza * 0.62F;
            float cima = c.Y - altezza / 2F;
            float yBraccio = cima + altezza * 0.30F;

            float t = spessore / 2F;
            float a = larghezzaBraccio / 2F;
            float basso = cima + altezza;
            float braccioSopra = yBraccio - t;
            float braccioSotto = yBraccio + t;

            // Unica sagoma a croce (12 vertici), così il bordo non attraversa l'incrocio.
            var sagoma = new[]
            {
                new PointF(c.X - t, cima),
                new PointF(c.X + t, cima),
                new PointF(c.X + t, braccioSopra),
                new PointF(c.X + a, braccioSopra),
                new PointF(c.X + a, braccioSotto),
                new PointF(c.X + t, braccioSotto),
                new PointF(c.X + t, basso),
                new PointF(c.X - t, basso),
                new PointF(c.X - t, braccioSotto),
                new PointF(c.X - a, braccioSotto),
                new PointF(c.X - a, braccioSopra),
                new PointF(c.X - t, braccioSopra)
            };

            using (var pennello = new LinearGradientBrush(
                new RectangleF(c.X - a, cima, a * 2F, altezza),
                chiaro, scuro, 45F))
            {
                g.FillPolygon(pennello, sagoma);
            }

            using var penna = new Pen(bordo, Math.Max(1F, spessore * 0.1F)) { LineJoin = LineJoin.Round };
            g.DrawPolygon(penna, sagoma);
        }
    }
}
