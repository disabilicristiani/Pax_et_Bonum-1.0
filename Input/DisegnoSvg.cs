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
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Input
{
    // =============================================================
    // DISEGNO VETTORIALE (sottoinsieme semplice di SVG)
    // =============================================================
    //
    // Legge le scene dei Misteri (vedi SceneMisteri) e le dipinge con
    // GDI+, senza immagini né librerie esterne. Supporta solo quanto
    // serve alle scene:
    //   rect, circle, ellipse, line, polygon, polyline, path (M L H V C Q Z),
    //   g con transform (translate / scale / rotate),
    //   fill, stroke, stroke-width, stroke-linecap, stroke-linejoin,
    //   opacity, fill-opacity, stroke-opacity,
    //   gradienti lineari e radiali (userSpaceOnUse).
    // =============================================================
    public sealed class DisegnoSvg
    {
        private static readonly Dictionary<string, DisegnoSvg?> _cache = new Dictionary<string, DisegnoSvg?>();

        // Restituisce il disegno della scena indicata (nullo se non esiste).
        // Usa lo stile scelto nelle Impostazioni (Claude / Gemini); la cache
        // distingue i due stili, quindi un cambio di stile ha effetto subito.
        public static DisegnoSvg? Da(string chiave)
        {
            OrigineScena origine = ImpostazioniScene.Origine;
            string chiaveCache = origine + ":" + chiave;

            if (_cache.TryGetValue(chiaveCache, out DisegnoSvg? gia))
            {
                return gia;
            }

            DisegnoSvg? disegno = null;
            string testo = SceneMisteri.OttieniSvg(chiave, origine);

            if (!string.IsNullOrEmpty(testo))
            {
                try
                {
                    disegno = new DisegnoSvg(testo);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Errore lettura scena " + chiave + ": " + ex.Message);
                }
            }

            _cache[chiaveCache] = disegno;
            return disegno;
        }

        // ---------------------------------------------------------
        // MODELLO
        // ---------------------------------------------------------

        private sealed class Gradiente
        {
            public bool Radiale;

            // true = coordinate della scena (userSpaceOnUse); false = frazioni
            // del rettangolo della forma (objectBoundingBox, il valore predefinito).
            public bool SpazioUtente;
            public float X1, Y1, X2, Y2, Cx, Cy, R;
            public readonly List<(float Offset, Color Colore)> Stop = new List<(float Offset, Color Colore)>();
        }

        private sealed class Stile
        {
            public string Fill = "#000000";
            public string Stroke = "none";
            public float LarghezzaTratto = 1F;
            public float Opacita = 1F;
            public LineCap Cap = LineCap.Flat;
            public LineJoin Join = LineJoin.Miter;
            public string? Tratteggio;

            public Stile Copia()
            {
                return (Stile)MemberwiseClone();
            }
        }

        private abstract class Nodo
        {
        }

        private sealed class NodoGruppo : Nodo
        {
            public string? Trasformazione;
            public readonly List<Nodo> Figli = new List<Nodo>();
        }

        private sealed class NodoForma : Nodo
        {
            public GraphicsPath Percorso = new GraphicsPath();
            public string Fill = "none";
            public string Stroke = "none";
            public float LarghezzaTratto = 1F;
            public float OpacitaFill = 1F;
            public float OpacitaTratto = 1F;
            public LineCap Cap = LineCap.Flat;
            public LineJoin Join = LineJoin.Miter;
            public string? Tratteggio;
        }

        private readonly Dictionary<string, Gradiente> _gradienti = new Dictionary<string, Gradiente>();
        private readonly NodoGruppo _radice;

        private DisegnoSvg(string svg)
        {
            XDocument documento = XDocument.Parse(svg);
            XElement radice = documento.Root ?? throw new InvalidOperationException("SVG vuoto");

            foreach (XElement e in radice.Descendants())
            {
                string nome = e.Name.LocalName;

                if (nome == "linearGradient" || nome == "radialGradient")
                {
                    LeggiGradiente(e);
                }
            }

            _radice = LeggiFigli(radice, new Stile(), null);
        }

        // ---------------------------------------------------------
        // LETTURA
        // ---------------------------------------------------------

        private static string? Attr(XElement e, string nome)
        {
            return (string?)e.Attribute(nome);
        }

        private static float F(string? testo, float predefinito)
        {
            if (string.IsNullOrWhiteSpace(testo))
            {
                return predefinito;
            }

            return float.TryParse(testo, NumberStyles.Float, CultureInfo.InvariantCulture, out float v)
                ? v
                : predefinito;
        }

        private static float Limita01(float v)
        {
            return v < 0F ? 0F : (v > 1F ? 1F : v);
        }

        private static Color ParseColore(string? testo)
        {
            if (string.IsNullOrWhiteSpace(testo))
            {
                return Color.Black;
            }

            testo = testo.Trim();

            if (testo[0] == '#')
            {
                string esa = testo.Substring(1);

                if (esa.Length == 3)
                {
                    esa = "" + esa[0] + esa[0] + esa[1] + esa[1] + esa[2] + esa[2];
                }

                if (esa.Length == 6 && int.TryParse(esa, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb))
                {
                    return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
                }

                return Color.Black;
            }

            switch (testo.ToLowerInvariant())
            {
                case "white": return Color.White;
                case "black": return Color.Black;
                default: return Color.Black;
            }
        }

        private static Color Moltiplica(Color c, float opacita)
        {
            int alfa = (int)Math.Round(c.A * Limita01(opacita));
            return Color.FromArgb(alfa, c.R, c.G, c.B);
        }

        private void LeggiGradiente(XElement e)
        {
            string? id = Attr(e, "id");

            if (id == null)
            {
                return;
            }

            var g = new Gradiente
            {
                Radiale = e.Name.LocalName == "radialGradient",
                SpazioUtente = Attr(e, "gradientUnits") == "userSpaceOnUse",
                X1 = F(Attr(e, "x1"), 0F),
                Y1 = F(Attr(e, "y1"), 0F),
                X2 = F(Attr(e, "x2"), 0F),
                Y2 = F(Attr(e, "y2"), 0F),
                Cx = F(Attr(e, "cx"), 0F),
                Cy = F(Attr(e, "cy"), 0F),
                R = F(Attr(e, "r"), 0F)
            };

            // Senza gradientUnits i valori sono frazioni (0..1) della forma:
            // x2 predefinito = 1, cx/cy/r predefiniti = 0.5.
            if (!g.SpazioUtente)
            {
                g.X2 = F(Attr(e, "x2"), 1F);
                g.Cx = F(Attr(e, "cx"), 0.5F);
                g.Cy = F(Attr(e, "cy"), 0.5F);
                g.R = F(Attr(e, "r"), 0.5F);
            }

            foreach (XElement st in e.Elements())
            {
                if (st.Name.LocalName != "stop")
                {
                    continue;
                }

                float offset = Limita01(F(Attr(st, "offset"), 0F));
                Color colore = ParseColore(Attr(st, "stop-color"));
                float alfa = Limita01(F(Attr(st, "stop-opacity"), 1F));

                g.Stop.Add((offset, Color.FromArgb((int)Math.Round(255F * alfa), colore.R, colore.G, colore.B)));
            }

            _gradienti[id] = g;
        }

        // Stile ereditato: fill, stroke e simili passano ai figli; l'opacità
        // si moltiplica (approssimazione dell'opacità di gruppo).
        private static Stile Eredita(XElement e, Stile padre)
        {
            Stile st = padre.Copia();

            string? v = Attr(e, "fill");
            if (v != null) st.Fill = v;

            v = Attr(e, "stroke");
            if (v != null) st.Stroke = v;

            v = Attr(e, "stroke-width");
            if (v != null) st.LarghezzaTratto = F(v, st.LarghezzaTratto);

            v = Attr(e, "stroke-dasharray");
            if (v != null) st.Tratteggio = v == "none" ? null : v;

            v = Attr(e, "stroke-linecap");
            if (v != null)
            {
                st.Cap = v == "round" ? LineCap.Round : (v == "square" ? LineCap.Square : LineCap.Flat);
            }

            v = Attr(e, "stroke-linejoin");
            if (v != null)
            {
                st.Join = v == "round" ? LineJoin.Round : (v == "bevel" ? LineJoin.Bevel : LineJoin.Miter);
            }

            st.Opacita = padre.Opacita * Limita01(F(Attr(e, "opacity"), 1F));
            return st;
        }

        private NodoGruppo LeggiFigli(XElement genitore, Stile stile, string? trasformazione)
        {
            var gruppo = new NodoGruppo { Trasformazione = trasformazione };

            foreach (XElement e in genitore.Elements())
            {
                string nome = e.Name.LocalName;

                if (nome == "defs" || nome == "linearGradient" || nome == "radialGradient")
                {
                    continue;
                }

                if (nome == "g")
                {
                    gruppo.Figli.Add(LeggiFigli(e, Eredita(e, stile), Attr(e, "transform")));
                    continue;
                }

                NodoForma? forma = LeggiForma(e, stile);

                if (forma != null)
                {
                    gruppo.Figli.Add(forma);
                }
            }

            return gruppo;
        }

        private static float[] Numeri(string? testo)
        {
            if (string.IsNullOrWhiteSpace(testo))
            {
                return new float[0];
            }

            string[] parti = testo.Split(new[] { ' ', ',', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            var lista = new List<float>();

            foreach (string p in parti)
            {
                if (float.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                {
                    lista.Add(v);
                }
            }

            return lista.ToArray();
        }

        private NodoForma? LeggiForma(XElement e, Stile padre)
        {
            Stile st = Eredita(e, padre);
            var percorso = new GraphicsPath(FillMode.Winding);

            switch (e.Name.LocalName)
            {
                case "rect":
                    {
                        float x = F(Attr(e, "x"), 0F);
                        float y = F(Attr(e, "y"), 0F);
                        float w = F(Attr(e, "width"), 0F);
                        float h = F(Attr(e, "height"), 0F);
                        float r = Math.Min(F(Attr(e, "rx"), 0F), Math.Min(w, h) / 2F);

                        if (r <= 0F)
                        {
                            percorso.AddRectangle(new RectangleF(x, y, w, h));
                        }
                        else
                        {
                            float d = r * 2F;
                            percorso.AddArc(x, y, d, d, 180F, 90F);
                            percorso.AddArc(x + w - d, y, d, d, 270F, 90F);
                            percorso.AddArc(x + w - d, y + h - d, d, d, 0F, 90F);
                            percorso.AddArc(x, y + h - d, d, d, 90F, 90F);
                            percorso.CloseFigure();
                        }

                        break;
                    }

                case "circle":
                    {
                        float cx = F(Attr(e, "cx"), 0F);
                        float cy = F(Attr(e, "cy"), 0F);
                        float r = F(Attr(e, "r"), 0F);
                        percorso.AddEllipse(cx - r, cy - r, r * 2F, r * 2F);
                        break;
                    }

                case "ellipse":
                    {
                        float cx = F(Attr(e, "cx"), 0F);
                        float cy = F(Attr(e, "cy"), 0F);
                        float rx = F(Attr(e, "rx"), 0F);
                        float ry = F(Attr(e, "ry"), 0F);
                        percorso.AddEllipse(cx - rx, cy - ry, rx * 2F, ry * 2F);
                        break;
                    }

                case "line":
                    {
                        percorso.AddLine(
                            F(Attr(e, "x1"), 0F), F(Attr(e, "y1"), 0F),
                            F(Attr(e, "x2"), 0F), F(Attr(e, "y2"), 0F));
                        break;
                    }

                case "polygon":
                case "polyline":
                    {
                        float[] n = Numeri(Attr(e, "points"));
                        int punti = n.Length / 2;

                        if (punti < 2)
                        {
                            return null;
                        }

                        var pts = new PointF[punti];

                        for (int i = 0; i < punti; i++)
                        {
                            pts[i] = new PointF(n[i * 2], n[i * 2 + 1]);
                        }

                        if (e.Name.LocalName == "polygon")
                        {
                            percorso.AddPolygon(pts);
                        }
                        else
                        {
                            percorso.AddLines(pts);
                        }

                        break;
                    }

                case "path":
                    {
                        percorso.Dispose();
                        percorso = CreaPercorso(Attr(e, "d") ?? "");
                        break;
                    }

                default:
                    percorso.Dispose();
                    return null;
            }

            return new NodoForma
            {
                Percorso = percorso,
                Fill = st.Fill,
                Stroke = st.Stroke,
                LarghezzaTratto = st.LarghezzaTratto,
                OpacitaFill = st.Opacita * Limita01(F(Attr(e, "fill-opacity"), 1F)),
                OpacitaTratto = st.Opacita * Limita01(F(Attr(e, "stroke-opacity"), 1F)),
                Cap = st.Cap,
                Join = st.Join,
                Tratteggio = st.Tratteggio
            };
        }

        // ---------------------------------------------------------
        // PERCORSI (M L H V C Q T A Z, assoluti e relativi)
        // ---------------------------------------------------------

        private static readonly Regex TokenPercorso = new Regex(
            @"[MmLlHhVvCcQqTtAaZz]|[-+]?(?:\d*\.\d+|\d+\.?)(?:[eE][-+]?\d+)?",
            RegexOptions.Compiled);

        private static float Num(MatchCollection t, ref int i)
        {
            float v = 0F;

            if (i < t.Count)
            {
                float.TryParse(t[i].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
                i++;
            }

            return v;
        }

        private static PointF Punto(MatchCollection t, ref int i, bool relativo, PointF corrente)
        {
            float x = Num(t, ref i);
            float y = Num(t, ref i);
            return relativo ? new PointF(corrente.X + x, corrente.Y + y) : new PointF(x, y);
        }

        // Arco ellittico SVG (asse non ruotato) convertito in curve di Bezier.
        private static void AggiungiArco(
            GraphicsPath percorso, PointF da, float rx, float ry, bool grande, bool orario, PointF a)
        {
            rx = Math.Abs(rx);
            ry = Math.Abs(ry);

            if (rx < 0.0001F || ry < 0.0001F || (da.X == a.X && da.Y == a.Y))
            {
                percorso.AddLine(da, a);
                return;
            }

            double dx2 = (da.X - a.X) / 2.0;
            double dy2 = (da.Y - a.Y) / 2.0;

            // Raggi troppo piccoli: si allargano quanto basta.
            double lambda = dx2 * dx2 / ((double)rx * rx) + dy2 * dy2 / ((double)ry * ry);

            if (lambda > 1.0)
            {
                double f = Math.Sqrt(lambda);
                rx = (float)(rx * f);
                ry = (float)(ry * f);
            }

            double rx2 = (double)rx * rx;
            double ry2 = (double)ry * ry;
            double num = rx2 * ry2 - rx2 * dy2 * dy2 - ry2 * dx2 * dx2;
            double den = rx2 * dy2 * dy2 + ry2 * dx2 * dx2;
            double coef = (grande == orario ? -1.0 : 1.0) * Math.Sqrt(Math.Max(0.0, num / den));

            double cxp = coef * rx * dy2 / ry;
            double cyp = -coef * ry * dx2 / rx;
            double cx = cxp + (da.X + a.X) / 2.0;
            double cy = cyp + (da.Y + a.Y) / 2.0;

            double t1 = Math.Atan2((dy2 - cyp) / ry, (dx2 - cxp) / rx);
            double t2 = Math.Atan2((-dy2 - cyp) / ry, (-dx2 - cxp) / rx);
            double delta = t2 - t1;

            if (!orario && delta > 0.0)
            {
                delta -= 2.0 * Math.PI;
            }
            else if (orario && delta < 0.0)
            {
                delta += 2.0 * Math.PI;
            }

            int segmenti = (int)Math.Ceiling(Math.Abs(delta) / (Math.PI / 2.0));

            if (segmenti < 1)
            {
                segmenti = 1;
            }

            double passo = delta / segmenti;
            double k = 4.0 / 3.0 * Math.Tan(passo / 4.0);
            PointF corrente = da;

            for (int n = 0; n < segmenti; n++)
            {
                double ta = t1 + n * passo;
                double tb = ta + passo;

                double cosA = Math.Cos(ta), sinA = Math.Sin(ta);
                double cosB = Math.Cos(tb), sinB = Math.Sin(tb);

                var c1 = new PointF(
                    (float)(cx + rx * (cosA - k * sinA)),
                    (float)(cy + ry * (sinA + k * cosA)));
                var c2 = new PointF(
                    (float)(cx + rx * (cosB + k * sinB)),
                    (float)(cy + ry * (sinB - k * cosB)));
                var fine = n == segmenti - 1
                    ? a
                    : new PointF((float)(cx + rx * cosB), (float)(cy + ry * sinB));

                percorso.AddBezier(corrente, c1, c2, fine);
                corrente = fine;
            }
        }

        private static GraphicsPath CreaPercorso(string d)
        {
            var percorso = new GraphicsPath(FillMode.Winding);
            MatchCollection t = TokenPercorso.Matches(d);

            int i = 0;
            char comando = 'M';
            PointF corrente = PointF.Empty;
            PointF inizio = PointF.Empty;

            // Ultimo punto di controllo di una quadratica (per il comando T).
            PointF? ultimoQ = null;

            while (i < t.Count)
            {
                string token = t[i].Value;

                if (char.IsLetter(token[0]))
                {
                    comando = token[0];
                    i++;

                    if (comando == 'Z' || comando == 'z')
                    {
                        percorso.CloseFigure();
                        corrente = inizio;
                    }

                    continue;
                }

                bool rel = char.IsLower(comando);
                char maiuscolo = char.ToUpperInvariant(comando);

                if (maiuscolo != 'Q' && maiuscolo != 'T')
                {
                    ultimoQ = null;
                }

                switch (maiuscolo)
                {
                    case 'M':
                        {
                            PointF p = Punto(t, ref i, rel, corrente);
                            percorso.StartFigure();
                            corrente = p;
                            inizio = p;
                            comando = rel ? 'l' : 'L';
                            break;
                        }

                    case 'L':
                        {
                            PointF p = Punto(t, ref i, rel, corrente);
                            percorso.AddLine(corrente, p);
                            corrente = p;
                            break;
                        }

                    case 'H':
                        {
                            float x = Num(t, ref i);
                            PointF p = new PointF(rel ? corrente.X + x : x, corrente.Y);
                            percorso.AddLine(corrente, p);
                            corrente = p;
                            break;
                        }

                    case 'V':
                        {
                            float y = Num(t, ref i);
                            PointF p = new PointF(corrente.X, rel ? corrente.Y + y : y);
                            percorso.AddLine(corrente, p);
                            corrente = p;
                            break;
                        }

                    case 'C':
                        {
                            PointF c1 = Punto(t, ref i, rel, corrente);
                            PointF c2 = Punto(t, ref i, rel, corrente);
                            PointF p = Punto(t, ref i, rel, corrente);
                            percorso.AddBezier(corrente, c1, c2, p);
                            corrente = p;
                            break;
                        }

                    case 'Q':
                        {
                            PointF q = Punto(t, ref i, rel, corrente);
                            PointF p = Punto(t, ref i, rel, corrente);

                            // Quadratica -> cubica equivalente.
                            PointF c1 = new PointF(
                                corrente.X + 2F / 3F * (q.X - corrente.X),
                                corrente.Y + 2F / 3F * (q.Y - corrente.Y));
                            PointF c2 = new PointF(
                                p.X + 2F / 3F * (q.X - p.X),
                                p.Y + 2F / 3F * (q.Y - p.Y));

                            percorso.AddBezier(corrente, c1, c2, p);
                            corrente = p;
                            ultimoQ = q;
                            break;
                        }

                    case 'T':
                        {
                            PointF p = Punto(t, ref i, rel, corrente);

                            // Punto di controllo = riflesso del precedente.
                            PointF q = ultimoQ.HasValue
                                ? new PointF(2F * corrente.X - ultimoQ.Value.X, 2F * corrente.Y - ultimoQ.Value.Y)
                                : corrente;

                            PointF c1 = new PointF(
                                corrente.X + 2F / 3F * (q.X - corrente.X),
                                corrente.Y + 2F / 3F * (q.Y - corrente.Y));
                            PointF c2 = new PointF(
                                p.X + 2F / 3F * (q.X - p.X),
                                p.Y + 2F / 3F * (q.Y - p.Y));

                            percorso.AddBezier(corrente, c1, c2, p);
                            corrente = p;
                            ultimoQ = q;
                            break;
                        }

                    case 'A':
                        {
                            float rx = Num(t, ref i);
                            float ry = Num(t, ref i);
                            Num(t, ref i); // rotazione dell'asse: non supportata (sempre 0 nelle scene)
                            bool grande = Num(t, ref i) != 0F;
                            bool orario = Num(t, ref i) != 0F;
                            PointF p = Punto(t, ref i, rel, corrente);

                            AggiungiArco(percorso, corrente, rx, ry, grande, orario, p);
                            corrente = p;
                            break;
                        }

                    default:
                        i++;
                        break;
                }
            }

            return percorso;
        }

        // ---------------------------------------------------------
        // DISEGNO
        // ---------------------------------------------------------

        // Dipinge la scena nel rettangolo "destinazione" (ritagliato).
        // L'area "fuoco" (in coordinate della scena) viene adattata per intero
        // dentro la destinazione, centrata; il resto della scena (sfondo)
        // arriva fino ai bordi quando la destinazione è più larga o più alta.
        public void Disegna(Graphics g, RectangleF destinazione, RectangleF fuoco)
        {
            GraphicsState stato = g.Save();

            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.SetClip(destinazione);

                float scala = Math.Min(destinazione.Width / fuoco.Width, destinazione.Height / fuoco.Height);
                float tx = destinazione.X + destinazione.Width / 2F - (fuoco.X + fuoco.Width / 2F) * scala;
                float ty = destinazione.Y + destinazione.Height / 2F - (fuoco.Y + fuoco.Height / 2F) * scala;

                g.TranslateTransform(tx, ty);
                g.ScaleTransform(scala, scala);

                DisegnaGruppo(g, _radice);
            }
            finally
            {
                g.Restore(stato);
            }
        }

        private static readonly Regex TokenTrasformazione = new Regex(
            @"(translate|scale|rotate)\s*\(([^)]*)\)",
            RegexOptions.Compiled);

        private static void ApplicaTrasformazione(Graphics g, string? trasformazione)
        {
            if (string.IsNullOrWhiteSpace(trasformazione))
            {
                return;
            }

            foreach (Match m in TokenTrasformazione.Matches(trasformazione))
            {
                float[] v = Numeri(m.Groups[2].Value);

                if (v.Length == 0)
                {
                    continue;
                }

                switch (m.Groups[1].Value)
                {
                    case "translate":
                        g.TranslateTransform(v[0], v.Length > 1 ? v[1] : 0F);
                        break;

                    case "scale":
                        g.ScaleTransform(v[0], v.Length > 1 ? v[1] : v[0]);
                        break;

                    case "rotate":
                        if (v.Length >= 3)
                        {
                            g.TranslateTransform(v[1], v[2]);
                            g.RotateTransform(v[0]);
                            g.TranslateTransform(-v[1], -v[2]);
                        }
                        else
                        {
                            g.RotateTransform(v[0]);
                        }

                        break;
                }
            }
        }

        private void DisegnaGruppo(Graphics g, NodoGruppo gruppo)
        {
            foreach (Nodo nodo in gruppo.Figli)
            {
                if (nodo is NodoGruppo sotto)
                {
                    GraphicsState stato = g.Save();
                    ApplicaTrasformazione(g, sotto.Trasformazione);
                    DisegnaGruppo(g, sotto);
                    g.Restore(stato);
                }
                else if (nodo is NodoForma forma)
                {
                    DisegnaForma(g, forma);
                }
            }
        }

        private void DisegnaForma(Graphics g, NodoForma forma)
        {
            using (Brush? pennello = CreaPennello(forma.Fill, forma.OpacitaFill, forma.Percorso.GetBounds()))
            {
                if (pennello != null)
                {
                    g.FillPath(pennello, forma.Percorso);
                }
            }

            if (forma.Stroke != "none" && !string.IsNullOrEmpty(forma.Stroke) &&
                !forma.Stroke.StartsWith("url(", StringComparison.Ordinal) &&
                forma.LarghezzaTratto > 0F)
            {
                using (var penna = new Pen(Moltiplica(ParseColore(forma.Stroke), forma.OpacitaTratto), forma.LarghezzaTratto))
                {
                    penna.StartCap = forma.Cap;
                    penna.EndCap = forma.Cap;
                    penna.LineJoin = forma.Join;

                    if (!string.IsNullOrWhiteSpace(forma.Tratteggio))
                    {
                        float[] tratti = Numeri(forma.Tratteggio);

                        if (tratti.Length > 0)
                        {
                            if (tratti.Length % 2 == 1)
                            {
                                var doppio = new float[tratti.Length * 2];
                                tratti.CopyTo(doppio, 0);
                                tratti.CopyTo(doppio, tratti.Length);
                                tratti = doppio;
                            }

                            // GDI+ esprime i tratti in multipli dello spessore.
                            for (int n = 0; n < tratti.Length; n++)
                            {
                                tratti[n] = Math.Max(0.01F, tratti[n] / forma.LarghezzaTratto);
                            }

                            penna.DashPattern = tratti;
                        }
                    }

                    g.DrawPath(penna, forma.Percorso);
                }
            }
        }

        private Brush? CreaPennello(string fill, float opacita, RectangleF limiti)
        {
            if (string.IsNullOrEmpty(fill) || fill == "none")
            {
                return null;
            }

            if (fill.StartsWith("url(#", StringComparison.Ordinal))
            {
                int fine = fill.IndexOf(')');

                if (fine < 6)
                {
                    return null;
                }

                string id = fill.Substring(5, fine - 5);

                if (!_gradienti.TryGetValue(id, out Gradiente? gr) || gr.Stop.Count == 0)
                {
                    return null;
                }

                if (!gr.SpazioUtente)
                {
                    gr = InSpazioUtente(gr, limiti);
                }

                return gr.Radiale ? PennelloRadiale(gr, opacita) : PennelloLineare(gr, opacita);
            }

            return new SolidBrush(Moltiplica(ParseColore(fill), opacita));
        }

        // Converte un gradiente espresso in frazioni della forma nelle
        // coordinate della scena, usando il rettangolo della forma.
        private static Gradiente InSpazioUtente(Gradiente gr, RectangleF b)
        {
            var r = new Gradiente
            {
                Radiale = gr.Radiale,
                SpazioUtente = true,
                X1 = b.X + gr.X1 * b.Width,
                Y1 = b.Y + gr.Y1 * b.Height,
                X2 = b.X + gr.X2 * b.Width,
                Y2 = b.Y + gr.Y2 * b.Height,
                Cx = b.X + gr.Cx * b.Width,
                Cy = b.Y + gr.Cy * b.Height,
                R = gr.R * Math.Max(b.Width, b.Height)
            };

            r.Stop.AddRange(gr.Stop);
            return r;
        }

        // Colori e posizioni per ColorBlend (0 = inizio, 1 = fine). Per i
        // gradienti radiali di GDI+ la posizione 0 è il bordo e 1 il centro:
        // con "invertiti" si ribalta l'ordine.
        private static void PreparaStop(
            List<(float Offset, Color Colore)> stop,
            float opacita,
            bool invertiti,
            out Color[] colori,
            out float[] posizioni)
        {
            var l = new List<(float Offset, Color Colore)>();

            foreach (var s in stop)
            {
                l.Add((Limita01(s.Offset), Moltiplica(s.Colore, opacita)));
            }

            if (l[0].Offset > 0F)
            {
                l.Insert(0, (0F, l[0].Colore));
            }

            if (l[l.Count - 1].Offset < 1F)
            {
                l.Add((1F, l[l.Count - 1].Colore));
            }

            if (invertiti)
            {
                var r = new List<(float Offset, Color Colore)>();

                for (int i = l.Count - 1; i >= 0; i--)
                {
                    r.Add((1F - l[i].Offset, l[i].Colore));
                }

                l = r;
            }

            colori = new Color[l.Count];
            posizioni = new float[l.Count];

            for (int i = 0; i < l.Count; i++)
            {
                colori[i] = l[i].Colore;
                posizioni[i] = l[i].Offset;
            }
        }

        private static Brush PennelloLineare(Gradiente gr, float opacita)
        {
            PreparaStop(gr.Stop, opacita, false, out Color[] colori, out float[] posizioni);

            if (Math.Abs(gr.X1 - gr.X2) < 0.0001F && Math.Abs(gr.Y1 - gr.Y2) < 0.0001F)
            {
                return new SolidBrush(colori[colori.Length - 1]);
            }

            var pennello = new LinearGradientBrush(
                new PointF(gr.X1, gr.Y1),
                new PointF(gr.X2, gr.Y2),
                colori[0],
                colori[colori.Length - 1]);

            pennello.InterpolationColors = new ColorBlend(colori.Length)
            {
                Colors = colori,
                Positions = posizioni
            };

            pennello.WrapMode = WrapMode.TileFlipXY;
            return pennello;
        }

        private static Brush PennelloRadiale(Gradiente gr, float opacita)
        {
            PreparaStop(gr.Stop, opacita, true, out Color[] colori, out float[] posizioni);

            if (gr.R <= 0F)
            {
                return new SolidBrush(colori[colori.Length - 1]);
            }

            using (var cerchio = new GraphicsPath())
            {
                cerchio.AddEllipse(gr.Cx - gr.R, gr.Cy - gr.R, gr.R * 2F, gr.R * 2F);

                var pennello = new PathGradientBrush(cerchio);
                pennello.CenterPoint = new PointF(gr.Cx, gr.Cy);
                pennello.CenterColor = colori[colori.Length - 1];
                pennello.SurroundColors = new[] { colori[0] };

                pennello.InterpolationColors = new ColorBlend(colori.Length)
                {
                    Colors = colori,
                    Positions = posizioni
                };

                return pennello;
            }
        }
    }
}
