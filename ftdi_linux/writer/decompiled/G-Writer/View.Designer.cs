namespace G_Writer
{
    // Token: 0x0200000E RID: 14
    public partial class View : global::System.Windows.Forms.Form
    {
        // Token: 0x0600015F RID: 351 RVA: 0x00012B6C File Offset: 0x00010D6C
        protected override void Dispose(bool disposing)
        {
            if (disposing && this.components != null)
            {
                this.components.Dispose();
            }
            base.Dispose(disposing);
        }

        // Token: 0x06000160 RID: 352 RVA: 0x00012B8C File Offset: 0x00010D8C
        private void InitializeComponent()
        {
            global::System.ComponentModel.ComponentResourceManager resources = new global::System.ComponentModel.ComponentResourceManager(typeof(global::G_Writer.View));
            this.label1 = new global::System.Windows.Forms.Label();
            this.hexBox1 = new global::G_Writer.HexBox();
            base.SuspendLayout();
            this.label1.AutoSize = true;
            this.label1.Location = new global::System.Drawing.Point(33, 19);
            this.label1.Name = "label1";
            this.label1.Size = new global::System.Drawing.Size(41, 12);
            this.label1.TabIndex = 5;
            this.label1.Text = "label1";
            this.hexBox1.BackColor = global::System.Drawing.Color.White;
            this.hexBox1.ByteData = null;
            this.hexBox1.Font = new global::System.Drawing.Font("Courier New", 10f);
            this.hexBox1.Location = new global::System.Drawing.Point(13, 44);
            this.hexBox1.Margin = new global::System.Windows.Forms.Padding(4, 3, 4, 3);
            this.hexBox1.Name = "hexBox1";
            this.hexBox1.ScrollBackColor = global::System.Drawing.Color.Gainsboro;
            this.hexBox1.ScrollForeColor = global::System.Drawing.Color.Red;
            this.hexBox1.ScrollHighColor = global::System.Drawing.Color.Red;
            this.hexBox1.ScrollWidth = 20;
            this.hexBox1.Size = new global::System.Drawing.Size(701, 466);
            this.hexBox1.TabIndex = 4;
            this.hexBox1.Text = "hexBox1";
            this.hexBox1.TopLineStartIndex = 0;
            this.hexBox1.Click += new global::System.EventHandler(this.hexBox1_Click);
            this.hexBox1.MouseMove += new global::System.Windows.Forms.MouseEventHandler(this.hexBox1_MouseMove);
            base.AutoScaleDimensions = new global::System.Drawing.SizeF(6f, 12f);
            base.AutoScaleMode = global::System.Windows.Forms.AutoScaleMode.Font;
            base.ClientSize = new global::System.Drawing.Size(725, 522);
            base.Controls.Add(this.label1);
            base.Controls.Add(this.hexBox1);
            base.FormBorderStyle = global::System.Windows.Forms.FormBorderStyle.FixedSingle;
            base.Icon = (global::System.Drawing.Icon)resources.GetObject("$this.Icon");
            base.MaximizeBox = false;
            base.Name = "View";
            this.Text = "View";
            base.ResumeLayout(false);
            base.PerformLayout();
        }

        // Token: 0x04000197 RID: 407
        private global::System.ComponentModel.IContainer components;

        // Token: 0x04000198 RID: 408
        private global::G_Writer.HexBox hexBox1;

        // Token: 0x04000199 RID: 409
        private global::System.Windows.Forms.Label label1;
    }
}
