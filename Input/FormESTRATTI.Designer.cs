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

namespace Listbox
{
    partial class FormESTRATTI
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormESTRATTI));
            label_estrazione = new Label();
            label_eternoRiposo = new RichTextBox();
            label_preghieraSangue = new Label();
            label_preghieraGesuMaria = new Label();
            panel_numeri = new Panel();
            button_reset = new Button();
            button_suffraga = new Button();
            button_rosario = new Button();
            button_rosarioStop = new Button();
            button_esporta = new Button();
            SuspendLayout();
            // 
            // label_estrazione
            // 
            label_estrazione.BackColor = Color.FromArgb(25, 55, 109);
            label_estrazione.Dock = DockStyle.Top;
            label_estrazione.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            label_estrazione.ForeColor = Color.White;
            label_estrazione.Location = new Point(0, 0);
            label_estrazione.Margin = new Padding(2, 0, 2, 0);
            label_estrazione.Name = "label_estrazione";
            label_estrazione.Size = new Size(592, 92);
            label_estrazione.TabIndex = 2;
            label_estrazione.Text = "Premi ESTRAI per iniziare";
            label_estrazione.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label_eternoRiposo
            // 
            label_eternoRiposo.BackColor = Color.FromArgb(25, 55, 109);
            label_eternoRiposo.BorderStyle = BorderStyle.None;
            label_eternoRiposo.Dock = DockStyle.Top;
            label_eternoRiposo.Font = new Font("Segoe UI", 18F, FontStyle.Italic);
            label_eternoRiposo.ForeColor = Color.White;
            label_eternoRiposo.Location = new Point(0, 92);
            label_eternoRiposo.Margin = new Padding(2, 2, 2, 2);
            label_eternoRiposo.Name = "label_eternoRiposo";
            label_eternoRiposo.ReadOnly = true;
            label_eternoRiposo.ScrollBars = RichTextBoxScrollBars.None;
            label_eternoRiposo.Size = new Size(592, 89);
            label_eternoRiposo.TabIndex = 4;
            label_eternoRiposo.TabStop = false;
            label_eternoRiposo.Text = "";
            // 
            // label_preghieraSangue
            // 
            label_preghieraSangue.BackColor = Color.FromArgb(25, 55, 109);
            label_preghieraSangue.Dock = DockStyle.Top;
            label_preghieraSangue.Font = new Font("Segoe UI", 19F, FontStyle.Italic);
            label_preghieraSangue.ForeColor = Color.White;
            label_preghieraSangue.Location = new Point(0, 181);
            label_preghieraSangue.Margin = new Padding(2, 0, 2, 0);
            label_preghieraSangue.Name = "label_preghieraSangue";
            label_preghieraSangue.Padding = new Padding(19, 5, 19, 8);
            label_preghieraSangue.Size = new Size(592, 138);
            label_preghieraSangue.TabIndex = 5;
            label_preghieraSangue.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label_preghieraGesuMaria
            // 
            label_preghieraGesuMaria.BackColor = Color.FromArgb(25, 55, 109);
            label_preghieraGesuMaria.Dock = DockStyle.Top;
            label_preghieraGesuMaria.Font = new Font("Segoe UI", 19F, FontStyle.Italic);
            label_preghieraGesuMaria.ForeColor = Color.White;
            label_preghieraGesuMaria.Location = new Point(0, 319);
            label_preghieraGesuMaria.Margin = new Padding(2, 0, 2, 0);
            label_preghieraGesuMaria.Name = "label_preghieraGesuMaria";
            label_preghieraGesuMaria.Padding = new Padding(19, 5, 19, 8);
            label_preghieraGesuMaria.Size = new Size(592, 49);
            label_preghieraGesuMaria.TabIndex = 6;
            label_preghieraGesuMaria.TextAlign = ContentAlignment.MiddleCenter;
            label_preghieraGesuMaria.Visible = false;
            // 
            // panel_numeri
            // 
            panel_numeri.BackColor = Color.White;
            panel_numeri.Location = new Point(18, 326);
            panel_numeri.Margin = new Padding(2, 2, 2, 2);
            panel_numeri.Name = "panel_numeri";
            panel_numeri.Size = new Size(557, 509);
            panel_numeri.TabIndex = 1;
            panel_numeri.Paint += panel_numeri_Paint;
            panel_numeri.MouseClick += panel_numeri_MouseClick;
            // 
            // button_reset
            // 
            button_reset.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            button_reset.Location = new Point(376, 848);
            button_reset.Margin = new Padding(2, 2, 2, 2);
            button_reset.Name = "button_reset";
            button_reset.Size = new Size(128, 37);
            button_reset.TabIndex = 0;
            button_reset.Text = "Reset";
            button_reset.UseVisualStyleBackColor = true;
            button_reset.Click += button_reset_Click;
            // 
            // button_suffraga
            // 
            button_suffraga.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            button_suffraga.Location = new Point(88, 848);
            button_suffraga.Margin = new Padding(2, 2, 2, 2);
            button_suffraga.Name = "button_suffraga";
            button_suffraga.Size = new Size(128, 37);
            button_suffraga.TabIndex = 4;
            button_suffraga.Text = "▶  Suffraga";
            button_suffraga.UseVisualStyleBackColor = true;
            button_suffraga.Click += button_suffraga_Click;
            // 
            // button_rosario
            // 
            button_rosario.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            button_rosario.Location = new Point(160, 848);
            button_rosario.Margin = new Padding(2, 2, 2, 2);
            button_rosario.Name = "button_rosario";
            button_rosario.Size = new Size(140, 37);
            button_rosario.TabIndex = 5;
            button_rosario.Text = "▶  S. Rosario";
            button_rosario.UseVisualStyleBackColor = true;
            button_rosario.Click += button_rosario_Click;
            // 
            // button_rosarioStop
            // 
            button_rosarioStop.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            button_rosarioStop.Location = new Point(304, 848);
            button_rosarioStop.Margin = new Padding(2, 2, 2, 2);
            button_rosarioStop.Name = "button_rosarioStop";
            button_rosarioStop.Size = new Size(37, 37);
            button_rosarioStop.TabIndex = 6;
            button_rosarioStop.Text = "⏹";
            button_rosarioStop.UseVisualStyleBackColor = true;
            button_rosarioStop.Click += button_rosarioStop_Click;
            // 
            // button_esporta
            // 
            button_esporta.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            button_esporta.Location = new Point(232, 848);
            button_esporta.Margin = new Padding(2, 2, 2, 2);
            button_esporta.Name = "button_esporta";
            button_esporta.Size = new Size(128, 37);
            button_esporta.TabIndex = 3;
            button_esporta.Text = "Esporta";
            button_esporta.UseVisualStyleBackColor = true;
            button_esporta.Click += button_esporta_Click;
            // 
            // FormESTRATTI
            // 
            AutoScaleDimensions = new SizeF(12F, 30F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(592, 846);
            Controls.Add(button_esporta);
            Controls.Add(button_rosarioStop);
            Controls.Add(button_rosario);
            Controls.Add(button_suffraga);
            Controls.Add(button_reset);
            Controls.Add(panel_numeri);
            Controls.Add(label_preghieraGesuMaria);
            Controls.Add(label_preghieraSangue);
            Controls.Add(label_eternoRiposo);
            Controls.Add(label_estrazione);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            Icon = (Icon)resources.GetObject("$this.Icon");
            Margin = new Padding(2, 2, 2, 2);
            Name = "FormESTRATTI";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Pax et Bonum Sante Anime Purganti";
            Load += FormESTRATTI_Load;
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Label label_estrazione;
        private System.Windows.Forms.RichTextBox label_eternoRiposo;
        private System.Windows.Forms.Label label_preghieraSangue;
        private System.Windows.Forms.Label label_preghieraGesuMaria;
        private System.Windows.Forms.Panel panel_numeri;
        private System.Windows.Forms.Button button_reset;
        private System.Windows.Forms.Button button_suffraga;
        private System.Windows.Forms.Button button_rosario;
        private System.Windows.Forms.Button button_rosarioStop;
        private System.Windows.Forms.Button button_esporta;
    }
}