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

namespace Input
{
    partial class FormImpostazioniVoce
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormImpostazioniVoce));
            label_preghiere = new Label();
            checkBox_eternoRiposo = new CheckBox();
            checkBox_sangue = new CheckBox();
            checkBox_gesuMaria = new CheckBox();
            label_titolo = new Label();
            label_voce = new Label();
            comboBox_voci = new ComboBox();
            button_provaVoce = new Button();
            checkBox_muto = new CheckBox();
            button_ok = new Button();
            button_annulla = new Button();
            button_resetta = new Button();
            label1 = new Label();
            label2 = new Label();
            SuspendLayout();
            // 
            // label_preghiere
            // 
            label_preghiere.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
            label_preghiere.Location = new Point(19, 16);
            label_preghiere.Margin = new Padding(2, 0, 2, 0);
            label_preghiere.Name = "label_preghiere";
            label_preghiere.Size = new Size(392, 29);
            label_preghiere.TabIndex = 0;
            label_preghiere.Text = "Preghiere (pausa dopo la voce)";
            // 
            // checkBox_eternoRiposo
            // 
            checkBox_eternoRiposo.Checked = true;
            checkBox_eternoRiposo.CheckState = CheckState.Checked;
            checkBox_eternoRiposo.Font = new Font("Segoe UI", 13F);
            checkBox_eternoRiposo.Location = new Point(19, 52);
            checkBox_eternoRiposo.Margin = new Padding(2, 2, 2, 2);
            checkBox_eternoRiposo.Name = "checkBox_eternoRiposo";
            checkBox_eternoRiposo.Size = new Size(392, 31);
            checkBox_eternoRiposo.TabIndex = 1;
            checkBox_eternoRiposo.Text = "L'eterno riposo: pausa di 12 secondi";
            checkBox_eternoRiposo.UseVisualStyleBackColor = true;
            checkBox_eternoRiposo.CheckedChanged += checkBox_preghiera_CheckedChanged;
            // 
            // checkBox_sangue
            // 
            checkBox_sangue.Checked = true;
            checkBox_sangue.CheckState = CheckState.Checked;
            checkBox_sangue.Font = new Font("Segoe UI", 13F);
            checkBox_sangue.Location = new Point(19, 84);
            checkBox_sangue.Margin = new Padding(2, 2, 2, 2);
            checkBox_sangue.Name = "checkBox_sangue";
            checkBox_sangue.Size = new Size(392, 31);
            checkBox_sangue.TabIndex = 2;
            checkBox_sangue.Text = "Preziosissimo Sangue: pausa di 21 secondi";
            checkBox_sangue.UseVisualStyleBackColor = true;
            checkBox_sangue.CheckedChanged += checkBox_preghiera_CheckedChanged;
            // 
            // checkBox_gesuMaria
            // 
            checkBox_gesuMaria.Font = new Font("Segoe UI", 13F);
            checkBox_gesuMaria.Location = new Point(19, 117);
            checkBox_gesuMaria.Margin = new Padding(2, 2, 2, 2);
            checkBox_gesuMaria.Name = "checkBox_gesuMaria";
            checkBox_gesuMaria.Size = new Size(392, 31);
            checkBox_gesuMaria.TabIndex = 3;
            checkBox_gesuMaria.Text = "Gesù, Maria, Vi amo: pausa di 7 secondi";
            checkBox_gesuMaria.UseVisualStyleBackColor = true;
            checkBox_gesuMaria.CheckedChanged += checkBox_preghiera_CheckedChanged;
            // 
            // label_titolo
            // 
            label_titolo.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
            label_titolo.Location = new Point(19, 174);
            label_titolo.Margin = new Padding(2, 0, 2, 0);
            label_titolo.Name = "label_titolo";
            label_titolo.Size = new Size(288, 29);
            label_titolo.TabIndex = 4;
            label_titolo.Text = "Parlato";
            // 
            // label_voce
            // 
            label_voce.Font = new Font("Segoe UI", 17.5F);
            label_voce.Location = new Point(19, 203);
            label_voce.Margin = new Padding(2, 0, 2, 0);
            label_voce.Name = "label_voce";
            label_voce.Size = new Size(306, 34);
            label_voce.TabIndex = 5;
            label_voce.Text = "Voci italiane disponibili";
            // 
            // comboBox_voci
            // 
            comboBox_voci.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox_voci.Font = new Font("Segoe UI", 16F);
            comboBox_voci.Location = new Point(19, 246);
            comboBox_voci.Margin = new Padding(2, 2, 2, 2);
            comboBox_voci.Name = "comboBox_voci";
            comboBox_voci.Size = new Size(297, 58);
            comboBox_voci.TabIndex = 6;
            // 
            // button_provaVoce
            // 
            button_provaVoce.Font = new Font("Segoe UI", 14.5F);
            button_provaVoce.Location = new Point(19, 295);
            button_provaVoce.Margin = new Padding(2, 2, 2, 2);
            button_provaVoce.Name = "button_provaVoce";
            button_provaVoce.Size = new Size(144, 36);
            button_provaVoce.TabIndex = 7;
            button_provaVoce.Text = "&Prova";
            button_provaVoce.UseVisualStyleBackColor = true;
            button_provaVoce.Click += button_provaVoce_Click;
            // 
            // checkBox_muto
            // 
            checkBox_muto.Font = new Font("Segoe UI", 15F);
            checkBox_muto.Location = new Point(19, 345);
            checkBox_muto.Margin = new Padding(2, 2, 2, 2);
            checkBox_muto.Name = "checkBox_muto";
            checkBox_muto.Size = new Size(296, 31);
            checkBox_muto.TabIndex = 8;
            checkBox_muto.Text = "Disattiva parlato";
            checkBox_muto.UseVisualStyleBackColor = true;
            checkBox_muto.CheckedChanged += checkBox_muto_CheckedChanged;
            // 
            // button_ok
            // 
            button_ok.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            button_ok.Location = new Point(108, 413);
            button_ok.Margin = new Padding(2, 2, 2, 2);
            button_ok.Name = "button_ok";
            button_ok.Size = new Size(104, 36);
            button_ok.TabIndex = 9;
            button_ok.Text = "OK";
            button_ok.UseVisualStyleBackColor = true;
            button_ok.Click += button_ok_Click;
            // 
            // button_annulla
            // 
            button_annulla.Font = new Font("Segoe UI", 14F);
            button_annulla.Location = new Point(220, 413);
            button_annulla.Margin = new Padding(2, 2, 2, 2);
            button_annulla.Name = "button_annulla";
            button_annulla.Size = new Size(104, 36);
            button_annulla.TabIndex = 10;
            button_annulla.Text = "Annulla";
            button_annulla.UseVisualStyleBackColor = true;
            button_annulla.Click += button_annulla_Click;
            // 
            // button_resetta
            // 
            button_resetta.Font = new Font("Segoe UI", 14.5F);
            button_resetta.Location = new Point(19, 572);
            button_resetta.Margin = new Padding(2, 2, 2, 2);
            button_resetta.Name = "button_resetta";
            button_resetta.Size = new Size(144, 36);
            button_resetta.TabIndex = 13;
            button_resetta.Text = "&Reset";
            button_resetta.UseVisualStyleBackColor = true;
            button_resetta.Click += button_resetta_Click;
            // 
            // label1
            // 
            label1.Font = new Font("Segoe UI", 17.5F);
            label1.Location = new Point(19, 518);
            label1.Margin = new Padding(2, 0, 2, 0);
            label1.Name = "label1";
            label1.Size = new Size(306, 34);
            label1.TabIndex = 12;
            label1.Text = "Ricomincia dal principio";
            // 
            // label2
            // 
            label2.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
            label2.Location = new Point(19, 489);
            label2.Margin = new Padding(2, 0, 2, 0);
            label2.Name = "label2";
            label2.Size = new Size(288, 29);
            label2.TabIndex = 11;
            label2.Text = "Reset";
            // 
            // FormImpostazioniVoce
            // 
            AcceptButton = button_ok;
            AutoScaleDimensions = new SizeF(12F, 30F);
            AutoScaleMode = AutoScaleMode.Font;
            CancelButton = button_annulla;
            ClientSize = new Size(432, 628);
            Controls.Add(button_resetta);
            Controls.Add(label1);
            Controls.Add(label2);
            Controls.Add(button_annulla);
            Controls.Add(button_ok);
            Controls.Add(checkBox_muto);
            Controls.Add(button_provaVoce);
            Controls.Add(comboBox_voci);
            Controls.Add(label_voce);
            Controls.Add(label_titolo);
            Controls.Add(checkBox_gesuMaria);
            Controls.Add(checkBox_sangue);
            Controls.Add(checkBox_eternoRiposo);
            Controls.Add(label_preghiere);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            Icon = (Icon)resources.GetObject("$this.Icon");
            Margin = new Padding(2, 2, 2, 2);
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "FormImpostazioniVoce";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Impostazioni";
            FormClosing += FormImpostazioniVoce_FormClosing;
            Load += FormImpostazioniVoce_Load;
            ResumeLayout(false);
        }

        #endregion

        private Label label_preghiere;
        private CheckBox checkBox_eternoRiposo;
        private CheckBox checkBox_sangue;
        private CheckBox checkBox_gesuMaria;
        private Label label_titolo;
        private Label label_voce;
        private ComboBox comboBox_voci;
        private Button button_provaVoce;
        private CheckBox checkBox_muto;
        private Button button_ok;
        private Button button_annulla;
        private Button button_resetta;
        private Label label1;
        private Label label2;
    }
}
