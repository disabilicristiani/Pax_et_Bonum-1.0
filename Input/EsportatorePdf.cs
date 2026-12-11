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
using System.IO;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;

namespace Input
{
    // =============================================================
    // ESPORTATORE PDF
    // =============================================================
    //
    // Genera, sul Desktop dell'utente, un PDF in formato A4
    // orizzontale con l'elenco completo dei 90 suffragi per le
    // anime del Purgatorio, riproducendo (per quanto possibile
    // in stampa) il layout del quadro originale "PAX ET BONUM":
    // titolo, sottotitolo, testo introduttivo, elenco su 3
    // colonne e formula finale del Requiem.
    //
    // Richiede il pacchetto NuGet "PdfSharpCore" (MIT license):
    //   dotnet add package PdfSharpCore
    // =============================================================
    public static class EsportatorePdf
    {
        private const string NomeFile = "Suffragi_Anime_Purgatorio.pdf";

        public static string Esporta()
        {
            string cartellaDesktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string percorsoFile = Path.Combine(cartellaDesktop, NomeFile);

            // Va registrato prima di creare il primo XFont
            RisolutoreFontPdf.Registra();

            using (PdfDocument documento = new PdfDocument())
            {
                documento.Info.Title = "Suffragi Sante Anime del Purgatorio";
                documento.Info.Author = "Suffragio Anime";

                PdfPage pagina = documento.AddPage();
                pagina.Size = PdfSharpCore.PageSize.A4;
                pagina.Orientation = PdfSharpCore.PageOrientation.Landscape;

                using (XGraphics gfx = XGraphics.FromPdfPage(pagina))
                {
                    DisegnaPagina(gfx, pagina.Width, pagina.Height);
                }

                documento.Save(percorsoFile);
            }

            return percorsoFile;
        }

        private static void DisegnaPagina(XGraphics gfx, double larghezzaPagina, double altezzaPagina)
        {
            const double margine = 28;

            double x = margine;
            double y = margine;
            double larghezzaUtile = larghezzaPagina - margine * 2;

            XFont fontTitolo = new XFont(RisolutoreFontPdf.FamigliaMit, 11, XFontStyle.Bold);
            XFont fontSottotitolo = new XFont(RisolutoreFontPdf.FamigliaMit, 10, XFontStyle.Bold);
            XFont fontIntro = new XFont(RisolutoreFontPdf.FamigliaMit, 7.5, XFontStyle.Regular);
            XFont fontFooter = new XFont(RisolutoreFontPdf.FamigliaMit, 9, XFontStyle.Bold);

            XStringFormat centrato = new XStringFormat
            {
                Alignment = XStringAlignment.Center,
                LineAlignment = XLineAlignment.Near
            };

            // Cornice generale, come nel quadro originale
            gfx.DrawRectangle(XPens.Black, x - 6, y - 6, larghezzaUtile + 12, altezzaPagina - margine * 2 + 12);

            // Titolo
            gfx.DrawString("PAX ET BONUM", fontTitolo, XBrushes.Black,
                new XRect(x, y, larghezzaUtile, 22), centrato);
            y += 20;

            gfx.DrawLine(XPens.Black, x + 40, y, x + larghezzaUtile - 40, y);
            y += 10;

            // Sottotitolo
            gfx.DrawString(
                "MODO BREVE E FACILE PER SUFFRAGARE LE ANIME SANTE DEL PURGATORIO",
                fontSottotitolo, XBrushes.Black,
                new XRect(x, y, larghezzaUtile, 20), centrato);
            y += 26;

            // Testo introduttivo, centrato riga per riga (nessuna giustificazione)
            string intro =
                "Questo quadro si deve tenere affisso in un luogo in cui si passa più spesso. I numeri rispondenti alle righe di scrittura si devono tenere in una scatoletta appesa vicino " +
                "al quadro, affinché chiunque, passando, possa estrarre uno dei numeri, leggere la riga scritta, recitare un REQUIEM o altro, e poi rimettere il numero nella scatoletta.";

            XRect rettangoloIntro = new XRect(x + 20, y, larghezzaUtile - 40, 32);
            DisegnaTestoAvvoltoCentrato(gfx, intro, fontIntro, XBrushes.Black, rettangoloIntro);
            y += 36;

            // Elenco su 3 colonne (1-30 / 31-60 / 61-90).
            // Ogni colonna ha un proprio "cursore" verticale che avanza
            // in base all'altezza REALE di ogni voce (1 o 2 righe): così
            // una voce lunga (es. 38 o 88) sposta in basso solo le voci
            // successive della sua colonna, senza mai sovrapporsi.
            double yElenco = y;
            double altezzaFooter = 34;
            double altezzaDisponibile = (altezzaPagina - margine) - yElenco - altezzaFooter;

            const int colonne = 3;
            const int righePerColonna = 30;

            double larghezzaColonna = larghezzaUtile / colonne;
            double larghezzaNumero = 20;
            double spazioTraColonne = 10;
            double spazioTraVoci = 2;
            double larghezzaTesto = larghezzaColonna - larghezzaNumero - spazioTraColonne;

            // Auto-adattamento: si parte da una dimensione "desiderata" e, se il
            // testo delle 90 voci non ci sta nello spazio disponibile in una sola
            // pagina, si riduce gradualmente finché tutte e 3 le colonne entrano.
            // In questo modo il font resta il più grande possibile ma il layout
            // su singola pagina A4 orizzontale non viene mai violato.
            const double dimensioneFontDesiderata = 9.0;
            const double dimensioneFontMinima = 6.5;
            const double passoRiduzione = 0.25;

            double dimensioneFont = dimensioneFontDesiderata;
            XFont fontVoce;
            XFont fontNumero;
            double altezzaRigaTesto;

            while (true)
            {
                fontVoce = new XFont(RisolutoreFontPdf.FamigliaMit, dimensioneFont, XFontStyle.Regular);
                fontNumero = new XFont(RisolutoreFontPdf.FamigliaMit, dimensioneFont, XFontStyle.Bold);
                altezzaRigaTesto = gfx.MeasureString("Àg", fontVoce).Height;

                double[] altezzeColonnaProva = new double[colonne];

                for (int numero = 1; numero <= GestoreEstrazione.NumeroMassimo; numero++)
                {
                    int indiceProva = numero - 1;
                    int colonnaProva = indiceProva / righePerColonna;

                    string testoVoceProva = GestoreEstrazione.Intenzioni.TryGetValue(numero, out string voceProva) ? voceProva : string.Empty;
                    int righeProva = Math.Max(DividiInRighe(gfx, testoVoceProva, fontVoce, larghezzaTesto).Count, 1);

                    altezzeColonnaProva[colonnaProva] += righeProva * altezzaRigaTesto + spazioTraVoci;
                }

                double altezzaMassimaColonna = 0;
                foreach (double altezza in altezzeColonnaProva)
                {
                    altezzaMassimaColonna = Math.Max(altezzaMassimaColonna, altezza);
                }

                if (altezzaMassimaColonna <= altezzaDisponibile || dimensioneFont <= dimensioneFontMinima)
                {
                    break;
                }

                dimensioneFont -= passoRiduzione;
            }

            double[] cursoreColonna = { yElenco, yElenco, yElenco };

            for (int numero = 1; numero <= GestoreEstrazione.NumeroMassimo; numero++)
            {
                int indice = numero - 1;
                int colonna = indice / righePerColonna;

                double xColonna = x + colonna * larghezzaColonna;
                double yVoce = cursoreColonna[colonna];

                string testoVoce = GestoreEstrazione.Intenzioni.TryGetValue(numero, out string voce) ? voce : string.Empty;

                List<string> righeVoce = DividiInRighe(gfx, testoVoce, fontVoce, larghezzaTesto);

                gfx.DrawString(
                    numero + ".", fontNumero, XBrushes.Black,
                    new XRect(xColonna, yVoce, larghezzaNumero, altezzaRigaTesto),
                    new XStringFormat { Alignment = XStringAlignment.Near, LineAlignment = XLineAlignment.Near });

                double yRiga = yVoce;

                foreach (string riga in righeVoce)
                {
                    gfx.DrawString(
                        riga, fontVoce, XBrushes.Black,
                        new XRect(xColonna + larghezzaNumero, yRiga, larghezzaTesto, altezzaRigaTesto),
                        new XStringFormat { Alignment = XStringAlignment.Near, LineAlignment = XLineAlignment.Near });

                    yRiga += altezzaRigaTesto;
                }

                double altezzaVoce = Math.Max(righeVoce.Count, 1) * altezzaRigaTesto;
                cursoreColonna[colonna] += altezzaVoce + spazioTraVoci;
            }

            // Linee verticali di separazione fra le colonne
            for (int colonna = 1; colonna < colonne; colonna++)
            {
                double xLinea = x + colonna * larghezzaColonna - spazioTraColonne / 2;
                gfx.DrawLine(XPens.LightGray, xLinea, yElenco, xLinea, yElenco + altezzaDisponibile);
            }

            // Formula finale
            double yFooter = (altezzaPagina - margine) - altezzaFooter + 8;
            gfx.DrawLine(XPens.Black, x + 40, yFooter - 8, x + larghezzaUtile - 40, yFooter - 8);

            gfx.DrawString(
                "REQUIEM AETERNAM DONA EIS, DOMINE, ET LUX PERPETUA LUCEAT EIS. REQUIESCANT IN PACE. AMEN",
                fontFooter, XBrushes.Black,
                new XRect(x, yFooter, larghezzaUtile, 18), centrato);
        }

        // Variante centrata dello stesso word-wrap manuale: ogni riga
        // viene centrata orizzontalmente nel rettangolo, ma senza mai
        // "stirare" gli spazi fra le parole (niente giustificazione).
        private static void DisegnaTestoAvvoltoCentrato(
            XGraphics gfx,
            string testo,
            XFont font,
            XBrush pennello,
            XRect rettangolo)
        {
            if (string.IsNullOrWhiteSpace(testo))
            {
                return;
            }

            string[] parole = testo.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            double altezzaRiga = gfx.MeasureString("Àg", font).Height;
            double y = rettangolo.Y;
            string rigaCorrente = string.Empty;

            void DisegnaRiga(string riga)
            {
                gfx.DrawString(
                    riga, font, pennello,
                    new XRect(rettangolo.X, y, rettangolo.Width, altezzaRiga),
                    new XStringFormat { Alignment = XStringAlignment.Center, LineAlignment = XLineAlignment.Near });
            }

            foreach (string parola in parole)
            {
                string provaRiga = rigaCorrente.Length == 0 ? parola : rigaCorrente + " " + parola;
                double larghezzaProva = gfx.MeasureString(provaRiga, font).Width;

                if (larghezzaProva > rettangolo.Width && rigaCorrente.Length > 0)
                {
                    DisegnaRiga(rigaCorrente);
                    y += altezzaRiga;
                    rigaCorrente = parola;
                }
                else
                {
                    rigaCorrente = provaRiga;
                }
            }

            if (rigaCorrente.Length > 0)
            {
                DisegnaRiga(rigaCorrente);
            }
        }

        // Scrive un testo andando a capo "a mano", parola per parola,
        // sempre allineato a sinistra: non giustifica mai le righe e
        // mantiene sempre uno spazio singolo fra le parole.
        private static List<string> DividiInRighe(
            XGraphics gfx,
            string testo,
            XFont font,
            double larghezzaDisponibile)
        {
            List<string> righe = new List<string>();

            if (string.IsNullOrWhiteSpace(testo))
            {
                return righe;
            }

            string[] parole = testo.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string rigaCorrente = string.Empty;

            foreach (string parola in parole)
            {
                string provaRiga = rigaCorrente.Length == 0 ? parola : rigaCorrente + " " + parola;
                double larghezzaProva = gfx.MeasureString(provaRiga, font).Width;

                if (larghezzaProva > larghezzaDisponibile && rigaCorrente.Length > 0)
                {
                    righe.Add(rigaCorrente);
                    rigaCorrente = parola;
                }
                else
                {
                    rigaCorrente = provaRiga;
                }
            }

            if (rigaCorrente.Length > 0)
            {
                righe.Add(rigaCorrente);
            }

            return righe;
        }
    }
}