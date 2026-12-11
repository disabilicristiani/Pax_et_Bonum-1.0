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
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Input
{
    // Pannello che mostra l'illustrazione vettoriale del mistero in corso,
    // con dissolvenza incrociata tra una scena e la successiva.
    public sealed class ControlloScenaMistero : Control
    {
        public static readonly RectangleF Fuoco = new RectangleF(200, 50, 600, 500);
        private const int DurataDissolvenzaMs = 850;

        private Bitmap? _corrente;
        private Bitmap? _precedente;
        private string? _chiave;

        // Stile (Claude / Gemini) con cui e' stata disegnata la scena corrente.
        private OrigineScena _origineCorrente = ImpostazioniScene.Origine;
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 30 };
        private readonly Stopwatch _cronometro = new Stopwatch();
        private bool _inDissolvenza;

        public ControlloScenaMistero()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Black;
            TabStop = false;
            _timer.Tick += (s, e) =>
            {
                if (_cronometro.ElapsedMilliseconds >= DurataDissolvenzaMs)
                {
                    TerminaDissolvenza();
                }
                Invalidate();
            };
        }

        public void ImpostaScena(string? chiave)
        {
            if (string.IsNullOrEmpty(chiave)) { Azzera(); return; }
            if (chiave == _chiave && _corrente != null && _origineCorrente == ImpostazioniScene.Origine) return;
            _chiave = chiave;
            _origineCorrente = ImpostazioniScene.Origine;

            Bitmap? nuova = Renderizza(chiave);
            _precedente?.Dispose();
            _precedente = _corrente;
            _corrente = nuova;

            if (_precedente != null && IsHandleCreated)
            {
                _inDissolvenza = true;
                _cronometro.Restart();
                _timer.Start();
            }
            else
            {
                TerminaDissolvenza();
            }
            Invalidate();
        }

        public void Azzera()
        {
            _chiave = null;
            _timer.Stop();
            _inDissolvenza = false;
            _precedente?.Dispose(); _precedente = null;
            _corrente?.Dispose(); _corrente = null;
            Invalidate();
        }

        private void TerminaDissolvenza()
        {
            _timer.Stop();
            _cronometro.Reset();
            _inDissolvenza = false;
            _precedente?.Dispose();
            _precedente = null;
        }

        private Bitmap? Renderizza(string chiave)
        {
            int w = ClientSize.Width, h = ClientSize.Height;
            if (w < 8 || h < 8) return null;
            DisegnoSvg? disegno = DisegnoSvg.Da(chiave);
            if (disegno == null) return null;
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Black);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                disegno.Disegna(g, new RectangleF(0, 0, w, h), Fuoco);
            }
            return bmp;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            // Le bitmap dipendono dalle dimensioni: si rigenerano la scena corrente.
            if (_chiave != null && ClientSize.Width >= 8 && ClientSize.Height >= 8)
            {
                TerminaDissolvenza();
                _corrente?.Dispose();
                _origineCorrente = ImpostazioniScene.Origine;
                _corrente = Renderizza(_chiave);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Color.Black);
            if (_corrente != null)
            {
                if (_inDissolvenza && _precedente != null)
                {
                    float t = Math.Min(1f, _cronometro.ElapsedMilliseconds / (float)DurataDissolvenzaMs);
                    g.DrawImageUnscaled(_precedente, 0, 0);
                    using var attr = new ImageAttributes();
                    var cm = new ColorMatrix { Matrix33 = t };
                    attr.SetColorMatrix(cm, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                    g.DrawImage(_corrente, new Rectangle(0, 0, _corrente.Width, _corrente.Height),
                        0, 0, _corrente.Width, _corrente.Height, GraphicsUnit.Pixel, attr);
                }
                else
                {
                    g.DrawImageUnscaled(_corrente, 0, 0);
                }
            }
            using var pen = new Pen(Color.FromArgb(212, 175, 55), 3);
            g.DrawRectangle(pen, 1, 1, Width - 3, Height - 3);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _corrente?.Dispose();
                _precedente?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
