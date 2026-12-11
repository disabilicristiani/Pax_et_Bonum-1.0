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

using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;

namespace Input
{
    // Guida in linea: Risorse\Guida.html mostrata con WebView2 (se il runtime
    // manca, si apre nel browser predefinito). Le immagini future vanno in
    // Risorse\img.
    //
    // Uso:  FormGUIDA.Mostra();                 // inizio
    //       FormGUIDA.Mostra("estrai");         // oppure "estratti", "impostazioni"
    public sealed class FormGUIDA : Form
    {
        private static FormGUIDA istanza;

        private readonly WebView2 browser = new WebView2 { Dock = DockStyle.Fill };
        private readonly string fileGuida;
        private string ancora;
        private bool caricata;

        [DllImport("user32.dll")]
        private static extern bool EnableWindow(IntPtr hWnd, bool abilita);

        public static void Mostra(string ancora = "inizio")
        {
            string file = Path.Combine(AppContext.BaseDirectory, "Risorse", "Guida.html");

            if (!File.Exists(file))
            {
                MessageBox.Show("Non trovo la guida:\r\n\r\n" + file,
                    "Guida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (istanza != null && !istanza.IsDisposed)
            {
                // Una finestra modale aperta dopo la guida l'ha disabilitata.
                EnableWindow(istanza.Handle, true);

                if (istanza.WindowState == FormWindowState.Minimized)
                    istanza.WindowState = FormWindowState.Normal;

                istanza.VaiA(ancora);
                istanza.Activate();
                return;
            }

            if (!RuntimeWebView2Presente())
            {
                ApriNelBrowser(file);
                return;
            }

            // Senza proprietario: resta aperta anche quando FormESTRAI si
            // chiude per lasciare il posto a FormESTRATTI.
            istanza = new FormGUIDA(file, ancora);
            istanza.FormClosed += (s, e) => istanza = null;
            istanza.Show();
        }

        private FormGUIDA(string file, string ancoraIniziale)
        {
            fileGuida = file;
            ancora = ancoraIniziale;

            Text = "Pax et Bonum - Guida";
            if (File.Exists("purgatoriopax.ico"))
                Icon = FormESTRAI.CaricaIconaTrasparente("purgatoriopax.ico");

            MinimumSize = new Size(480, 360);

            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Size = new Size(Math.Min(1000, (int)(area.Width * 0.85)), Math.Min(820, (int)(area.Height * 0.9)));
            StartPosition = FormStartPosition.Manual;
            Location = new Point(area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);

            // Niente lampo bianco durante il caricamento.
            BackColor = Color.FromArgb(16, 32, 66);
            browser.DefaultBackgroundColor = BackColor;
            Controls.Add(browser);

            Load += async (s, e) =>
            {
                try
                {
                    string dati = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "PaxEtBonum", "WebView2");

                    CoreWebView2Environment ambiente = await CoreWebView2Environment.CreateAsync(null, dati);
                    await browser.EnsureCoreWebView2Async(ambiente);

                    CoreWebView2 web = browser.CoreWebView2;
                    web.Settings.AreDevToolsEnabled = false;
                    web.Settings.IsStatusBarEnabled = false;

                    web.NavigationCompleted += (s2, e2) =>
                    {
                        caricata = true;
                        VaiA(ancora);
                    };

                    web.Navigate(new Uri(fileGuida).AbsoluteUri);
                }
                catch
                {
                    if (IsDisposed || Disposing)
                        return;

                    ApriNelBrowser(fileGuida);
                    Close();
                }
            };
        }

        private void VaiA(string destinazione)
        {
            ancora = destinazione;

            if (!caricata || browser.CoreWebView2 == null)
                return;

            browser.CoreWebView2.ExecuteScriptAsync(
                "document.getElementById(" + JsonSerializer.Serialize(destinazione) + ")?.scrollIntoView();");
        }

        private static bool RuntimeWebView2Presente()
        {
            try
            {
                return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString());
            }
            catch
            {
                return false;
            }
        }

        private static void ApriNelBrowser(string file)
        {
            try
            {
                Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Non riesco ad aprire la guida:\r\n\r\n" + ex.Message,
                    "Guida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
