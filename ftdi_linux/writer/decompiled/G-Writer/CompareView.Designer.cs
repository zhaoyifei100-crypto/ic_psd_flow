namespace G_Writer
{
    // Token: 0x02000002 RID: 2
    public partial class CompareView : global::System.Windows.Forms.Form
    {
        // Token: 0x06000009 RID: 9 RVA: 0x000022CA File Offset: 0x000004CA
        protected override void Dispose(bool disposing)
        {
            if (disposing && this.components != null)
            {
                this.components.Dispose();
            }
            base.Dispose(disposing);
        }

        // Token: 0x0600000A RID: 10 RVA: 0x000022EC File Offset: 0x000004EC
        private void InitializeComponent()
        {
            global::System.ComponentModel.ComponentResourceManager resources = new global::System.ComponentModel.ComponentResourceManager(typeof(global::G_Writer.CompareView));
            this.hexBox1 = new global::G_Writer.HexBox();
            this.hexBox2 = new global::G_Writer.HexBox();
            this.label1 = new global::System.Windows.Forms.Label();
            this.button1 = new global::System.Windows.Forms.Button();
            this.button2 = new global::System.Windows.Forms.Button();
            base.SuspendLayout();
            this.hexBox1.BackColor = global::System.Drawing.Color.White;
            this.hexBox1.ByteData = null;
            this.hexBox1.Font = new global::System.Drawing.Font("Courier New", 10f);
            this.hexBox1.Location = new global::System.Drawing.Point(13, 60);
            this.hexBox1.Margin = new global::System.Windows.Forms.Padding(4, 3, 4, 3);
            this.hexBox1.Name = "hexBox1";
            this.hexBox1.ScrollBackColor = global::System.Drawing.Color.Gainsboro;
            this.hexBox1.ScrollForeColor = global::System.Drawing.Color.Red;
            this.hexBox1.ScrollHighColor = global::System.Drawing.Color.Red;
            this.hexBox1.ScrollWidth = 20;
            this.hexBox1.Size = new global::System.Drawing.Size(701, 301);
            this.hexBox1.TabIndex = 5;
            this.hexBox1.Text = "hexBox1";
            this.hexBox1.TopLineStartIndex = 0;
            this.hexBox1.Click += new global::System.EventHandler(this.hexBox1_Click);
            this.hexBox1.MouseMove += new global::System.Windows.Forms.MouseEventHandler(this.hexBox1_MouseMove);
            this.hexBox2.BackColor = global::System.Drawing.Color.White;
            this.hexBox2.ByteData = null;
            this.hexBox2.Font = new global::System.Drawing.Font("Courier New", 10f);
            this.hexBox2.Location = new global::System.Drawing.Point(13, 384);
            this.hexBox2.Margin = new global::System.Windows.Forms.Padding(4, 3, 4, 3);
            this.hexBox2.Name = "hexBox2";
            this.hexBox2.ScrollBackColor = global::System.Drawing.Color.Gainsboro;
            this.hexBox2.ScrollForeColor = global::System.Drawing.Color.Red;
            this.hexBox2.ScrollHighColor = global::System.Drawing.Color.Red;
            this.hexBox2.ScrollWidth = 20;
            this.hexBox2.Size = new global::System.Drawing.Size(701, 301);
            this.hexBox2.TabIndex = 6;
            this.hexBox2.Text = "hexBox2";
            this.hexBox2.TopLineStartIndex = 0;
            this.hexBox2.Click += new global::System.EventHandler(this.hexBox2_Click);
            this.hexBox2.MouseMove += new global::System.Windows.Forms.MouseEventHandler(this.hexBox2_MouseMove);
            this.label1.AutoSize = true;
            this.label1.Location = new global::System.Drawing.Point(21, 32);
            this.label1.Name = "label1";
            this.label1.Size = new global::System.Drawing.Size(41, 12);
            this.label1.TabIndex = 7;
            this.label1.Text = "label1";
            this.button1.Location = new global::System.Drawing.Point(599, 21);
            this.button1.Name = "button1";
            this.button1.Size = new global::System.Drawing.Size(75, 23);
            this.button1.TabIndex = 8;
            this.button1.Text = "Next";
            this.button1.UseVisualStyleBackColor = true;
            this.button1.Click += new global::System.EventHandler(this.button1_Click);
            this.button2.Location = new global::System.Drawing.Point(497, 21);
            this.button2.Name = "button2";
            this.button2.Size = new global::System.Drawing.Size(75, 23);
            this.button2.TabIndex = 9;
            this.button2.Text = "Prev";
            this.button2.UseVisualStyleBackColor = true;
            this.button2.Click += new global::System.EventHandler(this.button2_Click);
            base.AutoScaleDimensions = new global::System.Drawing.SizeF(6f, 12f);
            base.AutoScaleMode = global::System.Windows.Forms.AutoScaleMode.Font;
            base.ClientSize = new global::System.Drawing.Size(729, 697);
            base.Controls.Add(this.button2);
            base.Controls.Add(this.button1);
            base.Controls.Add(this.label1);
            base.Controls.Add(this.hexBox2);
            base.Controls.Add(this.hexBox1);
            base.FormBorderStyle = global::System.Windows.Forms.FormBorderStyle.FixedSingle;
            base.Icon = (global::System.Drawing.Icon)resources.GetObject("$this.Icon");
            base.MaximizeBox = false;
            base.Name = "CompareView";
            this.Text = "CompareView";
            base.ResumeLayout(false);
            base.PerformLayout();
        }

        // Token: 0x04000002 RID: 2
        private global::System.ComponentModel.IContainer components;

        // Token: 0x04000003 RID: 3
        private global::G_Writer.HexBox hexBox1;

        // Token: 0x04000004 RID: 4
        private global::G_Writer.HexBox hexBox2;

        // Token: 0x04000005 RID: 5
        private global::System.Windows.Forms.Label label1;

        // Token: 0x04000006 RID: 6
        private global::System.Windows.Forms.Button button1;

        // Token: 0x04000007 RID: 7
        private global::System.Windows.Forms.Button button2;
    }
}
