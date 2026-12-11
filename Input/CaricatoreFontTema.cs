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
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Input
{
    // =============================================================
    // FONT A TEMA INCORPORATO NEL PROGETTO
    // =============================================================
    //
    // "Cardo" è un font libero (licenza SIL Open Font License,
    // vedi Risorse/Font/OFL.txt) disegnato appositamente per la
    // tipografia classica e biblica: è quindi perfetto per il
    // titolo dell'estrazione e per la preghiera "L'eterno riposo...".
    //
    // I tre file .ttf (Regular, Italic, Bold) sono inclusi nel
    // progetto come EmbeddedResource (vedi il .csproj): finiscono
    // "dentro" l'eseguibile stesso, non accanto ad esso. Per questo
    // il font funziona SEMPRE, anche su un PC su cui non è mai
    // stato installato: non serve copiare alcun file .ttf, non
    // serve toccare il registro di Windows, e non lascia alcuna
    // traccia sul sistema dopo la chiusura del programma.
    //
    // Il meccanismo usato è System.Drawing.Text.PrivateFontCollection:
    // i byte del font vengono letti dalla risorsa incorporata e
    // copiati in un blocco di memoria non gestita con
    // AddMemoryFont(...). Da quel momento GDI+ tratta il font
    // esattamente come uno "vero", ma visibile solo a QUESTO
    // processo (non compare nell'elenco font di Windows).
    public static class CaricatoreFontTema
    {
        private static readonly PrivateFontCollection _collezione = new PrivateFontCollection();
        private static FontFamily _famiglia;
        private static bool _caricato;

        // Famiglia da usare per titolo, preghiera, bottoni e numeri
        // della griglia. Se per qualsiasi motivo il caricamento del
        // font incorporato dovesse fallire, si ripiega su "Segoe UI"
        // (sempre presente su Windows) invece di far crashare l'app.
        public static FontFamily Famiglia
        {
            get
            {
                CaricaSeNecessario();
                return _famiglia;
            }
        }

        private static void CaricaSeNecessario()
        {
            if (_caricato)
            {
                return;
            }

            _caricato = true;

            try
            {
                CaricaRisorsaIncorporata("Cardo-Regular.ttf");
                CaricaRisorsaIncorporata("Cardo-Italic.ttf");
                CaricaRisorsaIncorporata("Cardo-Bold.ttf");

                if (_collezione.Families.Length > 0)
                {
                    _famiglia = _collezione.Families[0];
                }
            }
            catch
            {
                _famiglia = null;
            }

            _famiglia ??= new FontFamily("Segoe UI");
        }

        // Legge un .ttf incorporato come risorsa e lo aggiunge alla
        // collezione privata di font di questo processo.
        private static void CaricaRisorsaIncorporata(string nomeFile)
        {
            Assembly assembly = typeof(CaricatoreFontTema).Assembly;

            string nomeRisorsa = Array.Find(
                assembly.GetManifestResourceNames(),
                nome => nome.EndsWith(nomeFile, StringComparison.OrdinalIgnoreCase));

            if (nomeRisorsa == null)
            {
                return;
            }

            using Stream stream = assembly.GetManifestResourceStream(nomeRisorsa);

            if (stream == null)
            {
                return;
            }

            byte[] dati = new byte[stream.Length];
            int letti = 0;

            while (letti < dati.Length)
            {
                int n = stream.Read(dati, letti, dati.Length - letti);
                if (n == 0)
                {
                    break;
                }

                letti += n;
            }

            // AddMemoryFont richiede che il blocco di memoria non
            // gestita resti valido finché il font è in uso, cioè per
            // tutta la vita del processo. Non viene mai liberato
            // esplicitamente con Marshal.FreeHGlobal: è un piccolo
            // blocco (poche centinaia di KB in totale) rilasciato
            // automaticamente dal sistema operativo alla chiusura
            // dell'applicazione, quindi non è una vera "perdita" di
            // memoria.
            IntPtr puntatore = Marshal.AllocHGlobal(dati.Length);
            Marshal.Copy(dati, 0, puntatore, dati.Length);
            _collezione.AddMemoryFont(puntatore, dati.Length);
        }
    }
}
