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
    partial class FormESTRAI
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormESTRAI));
            button_estrai = new Button();
            label_info = new Label();
            pictureBox1 = new PictureBox();
            button_impostazioniVoce = new Button();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            SuspendLayout();
            // 
            // button_estrai
            // 
            button_estrai.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            button_estrai.Location = new Point(142, 464);
            button_estrai.Margin = new Padding(2, 2, 2, 2);
            button_estrai.Name = "button_estrai";
            button_estrai.Size = new Size(120, 41);
            button_estrai.TabIndex = 0;
            button_estrai.Text = "ESTRAI";
            button_estrai.UseVisualStyleBackColor = true;
            button_estrai.Click += button_estrai_Click;
            // 
            // label_info
            // 
            label_info.Font = new Font("Segoe UI", 15F);
            label_info.ForeColor = Color.DimGray;
            label_info.Location = new Point(0, 516);
            label_info.Margin = new Padding(2, 0, 2, 0);
            label_info.Name = "label_info";
            label_info.Size = new Size(404, 24);
            label_info.TabIndex = 0;
            label_info.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // pictureBox1
            // 
            pictureBox1.Location = new Point(0, 10);
            pictureBox1.Margin = new Padding(2, 2, 2, 2);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(404, 449);
            pictureBox1.SizeMode = PictureBoxSizeMode.CenterImage;
            pictureBox1.TabIndex = 1;
            pictureBox1.TabStop = false;
            // 
            // button_impostazioniVoce
            // 
            button_impostazioniVoce.FlatAppearance.BorderSize = 0;
            button_impostazioniVoce.FlatStyle = FlatStyle.Flat;
            button_impostazioniVoce.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            button_impostazioniVoce.Location = new Point(377, 543);
            button_impostazioniVoce.Margin = new Padding(2, 2, 2, 2);
            button_impostazioniVoce.Name = "button_impostazioniVoce";
            button_impostazioniVoce.Size = new Size(27, 28);
            button_impostazioniVoce.TabIndex = 2;
            button_impostazioniVoce.Text = "⚙";
            button_impostazioniVoce.UseVisualStyleBackColor = true;
            button_impostazioniVoce.Click += button_impostazioniVoce_Click;
            // 
            // FormESTRAI
            // 
            AcceptButton = button_estrai;
            AutoScaleDimensions = new SizeF(12F, 30F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(404, 576);
            Controls.Add(pictureBox1);
            Controls.Add(label_info);
            Controls.Add(button_impostazioniVoce);
            Controls.Add(button_estrai);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            Icon = (Icon)resources.GetObject("$this.Icon");
            Margin = new Padding(2, 2, 2, 2);
            MaximizeBox = false;
            Name = "FormESTRAI";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Pax et Bonum";
            Load += FormESTRAI_Load;
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            ResumeLayout(false);
        }

        #endregion
        private System.Windows.Forms.Button button_estrai;
        private System.Windows.Forms.Label label_info;
        private PictureBox pictureBox1;
        private System.Windows.Forms.Button button_impostazioniVoce;
    }
}