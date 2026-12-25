namespace G_Writer
{
    // Token: 0x02000006 RID: 6
    public partial class ImageUpgrade_Control : global::System.Windows.Forms.Form
    {
        // Token: 0x0600005D RID: 93 RVA: 0x000042F4 File Offset: 0x000024F4
        protected override void Dispose(bool disposing)
        {
            if (disposing && this.components != null)
            {
                this.components.Dispose();
            }
            base.Dispose(disposing);
        }

        // Token: 0x0600005E RID: 94 RVA: 0x00004314 File Offset: 0x00002514
        private void InitializeComponent()
        {
            global::System.ComponentModel.ComponentResourceManager resources = new global::System.ComponentModel.ComponentResourceManager(typeof(global::G_Writer.ImageUpgrade_Control));
            this.bt_load_log = new global::System.Windows.Forms.Button();
            this.groupBox1 = new global::System.Windows.Forms.GroupBox();
            this.groupBox2 = new global::System.Windows.Forms.GroupBox();
            this.button2 = new global::System.Windows.Forms.Button();
            this.ImageContent = new global::System.Windows.Forms.PictureBox();
            this.groupBox1.SuspendLayout();
            this.groupBox2.SuspendLayout();
            ((global::System.ComponentModel.ISupportInitialize)this.ImageContent).BeginInit();
            base.SuspendLayout();
            this.bt_load_log.Location = new global::System.Drawing.Point(359, 24);
            this.bt_load_log.Name = "bt_load_log";
            this.bt_load_log.Size = new global::System.Drawing.Size(117, 43);
            this.bt_load_log.TabIndex = 0;
            this.bt_load_log.Text = "Load Logo";
            this.bt_load_log.UseVisualStyleBackColor = true;
            this.bt_load_log.Click += new global::System.EventHandler(this.bt_load_log_Click);
            this.groupBox1.Controls.Add(this.bt_load_log);
            this.groupBox1.Location = new global::System.Drawing.Point(12, 25);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new global::System.Drawing.Size(512, 399);
            this.groupBox1.TabIndex = 1;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "Update Data Setting";
            this.groupBox2.Controls.Add(this.ImageContent);
            this.groupBox2.Controls.Add(this.button2);
            this.groupBox2.Location = new global::System.Drawing.Point(547, 25);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Size = new global::System.Drawing.Size(232, 399);
            this.groupBox2.TabIndex = 2;
            this.groupBox2.TabStop = false;
            this.groupBox2.Text = "Configure";
            this.button2.Location = new global::System.Drawing.Point(20, 332);
            this.button2.Name = "button2";
            this.button2.Size = new global::System.Drawing.Size(197, 43);
            this.button2.TabIndex = 1;
            this.button2.Text = "Run";
            this.button2.UseVisualStyleBackColor = true;
            this.button2.Click += new global::System.EventHandler(this.button2_Click);
            this.ImageContent.Location = new global::System.Drawing.Point(20, 263);
            this.ImageContent.Name = "ImageContent";
            this.ImageContent.Size = new global::System.Drawing.Size(197, 63);
            this.ImageContent.TabIndex = 2;
            this.ImageContent.TabStop = false;
            this.ImageContent.DoubleClick += new global::System.EventHandler(this.ImageContent_DoubleClick);
            base.AutoScaleDimensions = new global::System.Drawing.SizeF(8f, 15f);
            base.AutoScaleMode = global::System.Windows.Forms.AutoScaleMode.Font;
            base.ClientSize = new global::System.Drawing.Size(800, 450);
            base.Controls.Add(this.groupBox2);
            base.Controls.Add(this.groupBox1);
            base.Icon = (global::System.Drawing.Icon)resources.GetObject("$this.Icon");
            base.Name = "ImageUpgrade_Control";
            this.Text = "ImageUpgrade_Control";
            this.groupBox1.ResumeLayout(false);
            this.groupBox2.ResumeLayout(false);
            ((global::System.ComponentModel.ISupportInitialize)this.ImageContent).EndInit();
            base.ResumeLayout(false);
        }

        // Token: 0x04000054 RID: 84
        private global::System.ComponentModel.IContainer components;

        // Token: 0x04000055 RID: 85
        private global::System.Windows.Forms.Button bt_load_log;

        // Token: 0x04000056 RID: 86
        private global::System.Windows.Forms.GroupBox groupBox1;

        // Token: 0x04000057 RID: 87
        private global::System.Windows.Forms.GroupBox groupBox2;

        // Token: 0x04000058 RID: 88
        private global::System.Windows.Forms.Button button2;

        // Token: 0x04000059 RID: 89
        private global::System.Windows.Forms.PictureBox ImageContent;
    }
}
