namespace G_Writer
{
    // Token: 0x02000008 RID: 8
    public partial class Main : global::System.Windows.Forms.Form
    {
        // Token: 0x060000B8 RID: 184 RVA: 0x0000A1C4 File Offset: 0x000083C4
        protected override void Dispose(bool disposing)
        {
            if (disposing && this.components != null)
            {
                this.components.Dispose();
            }
            base.Dispose(disposing);
            global::System.Environment.Exit(0);
        }

        // Token: 0x060000B9 RID: 185 RVA: 0x0000A1EC File Offset: 0x000083EC
        private void InitializeComponent()
        {
            global::System.ComponentModel.ComponentResourceManager resources = new global::System.ComponentModel.ComponentResourceManager(typeof(global::G_Writer.Main));
            this.menuStrip1 = new global::System.Windows.Forms.MenuStrip();
            this.openToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.openToolStripMenuItem1 = new global::System.Windows.Forms.ToolStripMenuItem();
            this.saveToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.genBinaryToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.openPatition1ToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.openPatition2ToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.openBootToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.partitionSize252KBToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.partitionSize124KBToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.partitionSize508KBToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.generateToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.viewProgramBufferToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.viewFlashMemoryToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.viewCompareToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.runToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.sendUserCommandToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.optionToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.steupToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.enableSRProtectToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.enableDualPatitionToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.enableFE2PToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.bootFromPar1ToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.bootFromPar2ToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.jTAG10KToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.toolStripMenuItem1 = new global::System.Windows.Forms.ToolStripMenuItem();
            this.toolStripMenuItem2 = new global::System.Windows.Forms.ToolStripMenuItem();
            this.helpToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.Help_Info = new global::System.Windows.Forms.ToolStripMenuItem();
            this.MsgOut = new global::System.Windows.Forms.RichTextBox();
            this.pbar = new global::System.Windows.Forms.ProgressBar();
            this.bt_read = new global::System.Windows.Forms.Button();
            this.bt_program = new global::System.Windows.Forms.Button();
            this.bt_erase = new global::System.Windows.Forms.Button();
            this.bt_load = new global::System.Windows.Forms.Button();
            this.bt_view = new global::System.Windows.Forms.Button();
            this.bt_resume = new global::System.Windows.Forms.Button();
            this.bt_halt = new global::System.Windows.Forms.Button();
            this.bt_auto = new global::System.Windows.Forms.Button();
            this.enableChipEraseToolStripMenuItem = new global::System.Windows.Forms.ToolStripMenuItem();
            this.menuStrip1.SuspendLayout();
            base.SuspendLayout();
            this.menuStrip1.ImageScalingSize = new global::System.Drawing.Size(20, 20);
            this.menuStrip1.Items.AddRange(new global::System.Windows.Forms.ToolStripItem[] { this.openToolStripMenuItem, this.runToolStripMenuItem, this.optionToolStripMenuItem, this.toolStripMenuItem1, this.helpToolStripMenuItem });
            this.menuStrip1.Location = new global::System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new global::System.Drawing.Size(475, 28);
            this.menuStrip1.TabIndex = 0;
            this.menuStrip1.Text = "menuStrip1";
            this.openToolStripMenuItem.DropDownItems.AddRange(new global::System.Windows.Forms.ToolStripItem[] { this.openToolStripMenuItem1, this.saveToolStripMenuItem, this.genBinaryToolStripMenuItem, this.viewProgramBufferToolStripMenuItem, this.viewFlashMemoryToolStripMenuItem, this.viewCompareToolStripMenuItem });
            this.openToolStripMenuItem.Name = "openToolStripMenuItem";
            this.openToolStripMenuItem.Size = new global::System.Drawing.Size(48, 24);
            this.openToolStripMenuItem.Text = "File";
            this.openToolStripMenuItem1.Name = "openToolStripMenuItem1";
            this.openToolStripMenuItem1.Size = new global::System.Drawing.Size(241, 26);
            this.openToolStripMenuItem1.Text = "Open";
            this.openToolStripMenuItem1.Click += new global::System.EventHandler(this.openToolStripMenuItem1_Click);
            this.saveToolStripMenuItem.Name = "saveToolStripMenuItem";
            this.saveToolStripMenuItem.Size = new global::System.Drawing.Size(241, 26);
            this.saveToolStripMenuItem.Text = "Save";
            this.saveToolStripMenuItem.Click += new global::System.EventHandler(this.saveToolStripMenuItem_Click);
            this.genBinaryToolStripMenuItem.DropDownItems.AddRange(new global::System.Windows.Forms.ToolStripItem[] { this.openPatition1ToolStripMenuItem, this.openPatition2ToolStripMenuItem, this.openBootToolStripMenuItem, this.generateToolStripMenuItem });
            this.genBinaryToolStripMenuItem.Name = "genBinaryToolStripMenuItem";
            this.genBinaryToolStripMenuItem.Size = new global::System.Drawing.Size(241, 26);
            this.genBinaryToolStripMenuItem.Text = "Gen Binary";
            this.openPatition1ToolStripMenuItem.Name = "openPatition1ToolStripMenuItem";
            this.openPatition1ToolStripMenuItem.Size = new global::System.Drawing.Size(211, 26);
            this.openPatition1ToolStripMenuItem.Text = "Open Partition 1";
            this.openPatition1ToolStripMenuItem.Click += new global::System.EventHandler(this.bt_load_p1_click);
            this.openPatition2ToolStripMenuItem.Name = "openPatition2ToolStripMenuItem";
            this.openPatition2ToolStripMenuItem.Size = new global::System.Drawing.Size(211, 26);
            this.openPatition2ToolStripMenuItem.Text = "Open Partition 2";
            this.openPatition2ToolStripMenuItem.Click += new global::System.EventHandler(this.bt_load_p2_click);
            this.openBootToolStripMenuItem.DropDownItems.AddRange(new global::System.Windows.Forms.ToolStripItem[] { this.partitionSize252KBToolStripMenuItem, this.partitionSize124KBToolStripMenuItem, this.partitionSize508KBToolStripMenuItem });
            this.openBootToolStripMenuItem.Name = "openBootToolStripMenuItem";
            this.openBootToolStripMenuItem.Size = new global::System.Drawing.Size(211, 26);
            this.openBootToolStripMenuItem.Text = "Select Boot";
            this.partitionSize252KBToolStripMenuItem.Name = "partitionSize252KBToolStripMenuItem";
            this.partitionSize252KBToolStripMenuItem.Size = new global::System.Drawing.Size(233, 26);
            this.partitionSize252KBToolStripMenuItem.Text = "PartitionSize 252KB";
            this.partitionSize252KBToolStripMenuItem.Click += new global::System.EventHandler(this.sel_252KB);
            this.partitionSize124KBToolStripMenuItem.Name = "partitionSize124KBToolStripMenuItem";
            this.partitionSize124KBToolStripMenuItem.Size = new global::System.Drawing.Size(233, 26);
            this.partitionSize124KBToolStripMenuItem.Text = "PartitionSize 124KB";
            this.partitionSize124KBToolStripMenuItem.Click += new global::System.EventHandler(this.sel_124KB);
            this.partitionSize508KBToolStripMenuItem.Name = "partitionSize508KBToolStripMenuItem";
            this.partitionSize508KBToolStripMenuItem.Size = new global::System.Drawing.Size(233, 26);
            this.partitionSize508KBToolStripMenuItem.Text = "PartitionSize 508KB";
            this.partitionSize508KBToolStripMenuItem.Click += new global::System.EventHandler(this.sel_508KB);
            this.generateToolStripMenuItem.Name = "generateToolStripMenuItem";
            this.generateToolStripMenuItem.Size = new global::System.Drawing.Size(211, 26);
            this.generateToolStripMenuItem.Text = "Generate";
            this.generateToolStripMenuItem.Click += new global::System.EventHandler(this.bt_gen_dual_partition_bin);
            this.viewProgramBufferToolStripMenuItem.Name = "viewProgramBufferToolStripMenuItem";
            this.viewProgramBufferToolStripMenuItem.Size = new global::System.Drawing.Size(241, 26);
            this.viewProgramBufferToolStripMenuItem.Text = "View Program Buffer";
            this.viewProgramBufferToolStripMenuItem.Click += new global::System.EventHandler(this.viewProgramBufferToolStripMenuItem_Click);
            this.viewFlashMemoryToolStripMenuItem.Name = "viewFlashMemoryToolStripMenuItem";
            this.viewFlashMemoryToolStripMenuItem.Size = new global::System.Drawing.Size(241, 26);
            this.viewFlashMemoryToolStripMenuItem.Text = "View Flash Memory";
            this.viewFlashMemoryToolStripMenuItem.Click += new global::System.EventHandler(this.viewFlashMemoryToolStripMenuItem_Click);
            this.viewCompareToolStripMenuItem.Name = "viewCompareToolStripMenuItem";
            this.viewCompareToolStripMenuItem.Size = new global::System.Drawing.Size(241, 26);
            this.viewCompareToolStripMenuItem.Text = "View Compare";
            this.viewCompareToolStripMenuItem.Click += new global::System.EventHandler(this.viewCompareToolStripMenuItem_Click);
            this.runToolStripMenuItem.DropDownItems.AddRange(new global::System.Windows.Forms.ToolStripItem[] { this.sendUserCommandToolStripMenuItem });
            this.runToolStripMenuItem.Name = "runToolStripMenuItem";
            this.runToolStripMenuItem.Size = new global::System.Drawing.Size(51, 24);
            this.runToolStripMenuItem.Text = "Run";
            this.sendUserCommandToolStripMenuItem.Name = "sendUserCommandToolStripMenuItem";
            this.sendUserCommandToolStripMenuItem.Size = new global::System.Drawing.Size(245, 26);
            this.sendUserCommandToolStripMenuItem.Text = "Send User Command";
            this.sendUserCommandToolStripMenuItem.Click += new global::System.EventHandler(this.sendUserCommandToolStripMenuItem_Click);
            this.optionToolStripMenuItem.DropDownItems.AddRange(new global::System.Windows.Forms.ToolStripItem[] { this.steupToolStripMenuItem, this.enableSRProtectToolStripMenuItem, this.enableDualPatitionToolStripMenuItem, this.enableFE2PToolStripMenuItem, this.bootFromPar1ToolStripMenuItem, this.bootFromPar2ToolStripMenuItem, this.jTAG10KToolStripMenuItem, this.enableChipEraseToolStripMenuItem });
            this.optionToolStripMenuItem.Name = "optionToolStripMenuItem";
            this.optionToolStripMenuItem.Size = new global::System.Drawing.Size(74, 24);
            this.optionToolStripMenuItem.Text = "Option";
            this.steupToolStripMenuItem.Name = "steupToolStripMenuItem";
            this.steupToolStripMenuItem.Size = new global::System.Drawing.Size(242, 26);
            this.steupToolStripMenuItem.Text = "Setup";
            this.steupToolStripMenuItem.Click += new global::System.EventHandler(this.steupToolStripMenuItem_Click);
            this.enableSRProtectToolStripMenuItem.Image = global::G_Writer.Properties.Resources.onoff;
            this.enableSRProtectToolStripMenuItem.Name = "enableSRProtectToolStripMenuItem";
            this.enableSRProtectToolStripMenuItem.Size = new global::System.Drawing.Size(242, 26);
            this.enableSRProtectToolStripMenuItem.Text = "Enable SR Protect";
            this.enableSRProtectToolStripMenuItem.Click += new global::System.EventHandler(this.enableSRProtectToolStripMenuItem_Click);
            this.enableDualPatitionToolStripMenuItem.Name = "enableDualPatitionToolStripMenuItem";
            this.enableDualPatitionToolStripMenuItem.Size = new global::System.Drawing.Size(242, 26);
            this.enableDualPatitionToolStripMenuItem.Text = "Enable Dual Partition";
            this.enableDualPatitionToolStripMenuItem.Click += new global::System.EventHandler(this.enableDualPatitionToolStripMenuItem_Click);
            this.enableFE2PToolStripMenuItem.Name = "enableFE2PToolStripMenuItem";
            this.enableFE2PToolStripMenuItem.Size = new global::System.Drawing.Size(242, 26);
            this.enableFE2PToolStripMenuItem.Text = "Enable FE2P";
            this.enableFE2PToolStripMenuItem.Click += new global::System.EventHandler(this.enableFE2PToolStripMenuItem_Click);
            this.bootFromPar1ToolStripMenuItem.Name = "bootFromPar1ToolStripMenuItem";
            this.bootFromPar1ToolStripMenuItem.Size = new global::System.Drawing.Size(242, 26);
            this.bootFromPar1ToolStripMenuItem.Text = "Boot From Par 1";
            this.bootFromPar1ToolStripMenuItem.Click += new global::System.EventHandler(this.bootFromPar1ToolStripMenuItem_Click);
            this.bootFromPar2ToolStripMenuItem.Name = "bootFromPar2ToolStripMenuItem";
            this.bootFromPar2ToolStripMenuItem.Size = new global::System.Drawing.Size(242, 26);
            this.bootFromPar2ToolStripMenuItem.Text = "Boot From Par 2";
            this.bootFromPar2ToolStripMenuItem.Click += new global::System.EventHandler(this.bootFromPar2ToolStripMenuItem_Click);
            this.jTAG10KToolStripMenuItem.Name = "jTAG10KToolStripMenuItem";
            this.jTAG10KToolStripMenuItem.Size = new global::System.Drawing.Size(242, 26);
            this.jTAG10KToolStripMenuItem.Text = "JTAG 10K";
            this.jTAG10KToolStripMenuItem.Click += new global::System.EventHandler(this.jTAG10KToolStripMenuItem_Click);
            this.toolStripMenuItem1.DropDownItems.AddRange(new global::System.Windows.Forms.ToolStripItem[] { this.toolStripMenuItem2 });
            this.toolStripMenuItem1.Name = "toolStripMenuItem1";
            this.toolStripMenuItem1.Size = new global::System.Drawing.Size(93, 24);
            this.toolStripMenuItem1.Text = "Extension";
            this.toolStripMenuItem1.Click += new global::System.EventHandler(this.toolStripMenuItem1_Click);
            this.toolStripMenuItem2.Name = "toolStripMenuItem2";
            this.toolStripMenuItem2.Size = new global::System.Drawing.Size(224, 26);
            this.toolStripMenuItem2.Text = "ImageUpgrade";
            this.toolStripMenuItem2.Click += new global::System.EventHandler(this.ImageUpgradeItem_Click);
            this.helpToolStripMenuItem.DropDownItems.AddRange(new global::System.Windows.Forms.ToolStripItem[] { this.Help_Info });
            this.helpToolStripMenuItem.Name = "helpToolStripMenuItem";
            this.helpToolStripMenuItem.Size = new global::System.Drawing.Size(58, 24);
            this.helpToolStripMenuItem.Text = "Help";
            this.Help_Info.Name = "Help_Info";
            this.Help_Info.Size = new global::System.Drawing.Size(120, 26);
            this.Help_Info.Text = "Info";
            this.Help_Info.Click += new global::System.EventHandler(this.Help_Info_Click);
            this.MsgOut.BackColor = global::System.Drawing.SystemColors.Info;
            this.MsgOut.BorderStyle = global::System.Windows.Forms.BorderStyle.FixedSingle;
            this.MsgOut.Font = new global::System.Drawing.Font("Arial Narrow", 12f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.MsgOut.Location = new global::System.Drawing.Point(0, 160);
            this.MsgOut.Name = "MsgOut";
            this.MsgOut.ReadOnly = true;
            this.MsgOut.ScrollBars = global::System.Windows.Forms.RichTextBoxScrollBars.ForcedVertical;
            this.MsgOut.Size = new global::System.Drawing.Size(475, 282);
            this.MsgOut.TabIndex = 9;
            this.MsgOut.Text = "";
            this.MsgOut.DoubleClick += new global::System.EventHandler(this.MsgOut_DoubleClick);
            this.MsgOut.KeyUp += new global::System.Windows.Forms.KeyEventHandler(this.MsgOut_KeyUp);
            this.pbar.Location = new global::System.Drawing.Point(0, 448);
            this.pbar.Name = "pbar";
            this.pbar.Size = new global::System.Drawing.Size(463, 21);
            this.pbar.TabIndex = 10;
            this.bt_read.Image = global::G_Writer.Properties.Resources.n8;
            this.bt_read.Location = new global::System.Drawing.Point(355, 89);
            this.bt_read.Name = "bt_read";
            this.bt_read.Size = new global::System.Drawing.Size(120, 65);
            this.bt_read.TabIndex = 8;
            this.bt_read.UseVisualStyleBackColor = true;
            this.bt_read.Click += new global::System.EventHandler(this.bt_read_Click);
            this.bt_program.Image = global::G_Writer.Properties.Resources.n7;
            this.bt_program.ImageAlign = global::System.Drawing.ContentAlignment.MiddleRight;
            this.bt_program.Location = new global::System.Drawing.Point(238, 89);
            this.bt_program.Name = "bt_program";
            this.bt_program.Size = new global::System.Drawing.Size(120, 65);
            this.bt_program.TabIndex = 7;
            this.bt_program.UseVisualStyleBackColor = true;
            this.bt_program.Click += new global::System.EventHandler(this.bt_program_Click);
            this.bt_erase.Image = global::G_Writer.Properties.Resources._3;
            this.bt_erase.Location = new global::System.Drawing.Point(119, 89);
            this.bt_erase.Name = "bt_erase";
            this.bt_erase.Size = new global::System.Drawing.Size(120, 65);
            this.bt_erase.TabIndex = 6;
            this.bt_erase.UseVisualStyleBackColor = true;
            this.bt_erase.Click += new global::System.EventHandler(this.bt_erase_Click);
            this.bt_load.Image = global::G_Writer.Properties.Resources.n5;
            this.bt_load.ImageAlign = global::System.Drawing.ContentAlignment.MiddleRight;
            this.bt_load.Location = new global::System.Drawing.Point(0, 89);
            this.bt_load.Name = "bt_load";
            this.bt_load.Size = new global::System.Drawing.Size(120, 65);
            this.bt_load.TabIndex = 5;
            this.bt_load.UseVisualStyleBackColor = true;
            this.bt_load.Click += new global::System.EventHandler(this.bt_load_click);
            this.bt_view.Image = global::G_Writer.Properties.Resources.n4;
            this.bt_view.ImageAlign = global::System.Drawing.ContentAlignment.MiddleRight;
            this.bt_view.Location = new global::System.Drawing.Point(355, 25);
            this.bt_view.Name = "bt_view";
            this.bt_view.Size = new global::System.Drawing.Size(120, 65);
            this.bt_view.TabIndex = 4;
            this.bt_view.UseVisualStyleBackColor = true;
            this.bt_view.Click += new global::System.EventHandler(this.bt_view_Click);
            this.bt_resume.Image = global::G_Writer.Properties.Resources.n3;
            this.bt_resume.ImageAlign = global::System.Drawing.ContentAlignment.MiddleRight;
            this.bt_resume.Location = new global::System.Drawing.Point(238, 25);
            this.bt_resume.Name = "bt_resume";
            this.bt_resume.Size = new global::System.Drawing.Size(120, 65);
            this.bt_resume.TabIndex = 3;
            this.bt_resume.UseVisualStyleBackColor = true;
            this.bt_resume.Click += new global::System.EventHandler(this.bt_resume_Click);
            this.bt_halt.Image = global::G_Writer.Properties.Resources.n2;
            this.bt_halt.Location = new global::System.Drawing.Point(119, 25);
            this.bt_halt.Name = "bt_halt";
            this.bt_halt.Size = new global::System.Drawing.Size(120, 65);
            this.bt_halt.TabIndex = 2;
            this.bt_halt.UseVisualStyleBackColor = true;
            this.bt_halt.Click += new global::System.EventHandler(this.bt_halt_Click);
            this.bt_auto.BackColor = global::System.Drawing.SystemColors.Window;
            this.bt_auto.Image = (global::System.Drawing.Image)resources.GetObject("bt_auto.Image");
            this.bt_auto.Location = new global::System.Drawing.Point(0, 25);
            this.bt_auto.Name = "bt_auto";
            this.bt_auto.RightToLeft = global::System.Windows.Forms.RightToLeft.Yes;
            this.bt_auto.Size = new global::System.Drawing.Size(120, 65);
            this.bt_auto.TabIndex = 1;
            this.bt_auto.TextAlign = global::System.Drawing.ContentAlignment.MiddleLeft;
            this.bt_auto.UseVisualStyleBackColor = false;
            this.bt_auto.Click += new global::System.EventHandler(this.bt_auto_Click);
            this.enableChipEraseToolStripMenuItem.Name = "enableChipEraseToolStripMenuItem";
            this.enableChipEraseToolStripMenuItem.Size = new global::System.Drawing.Size(242, 26);
            this.enableChipEraseToolStripMenuItem.Text = "Enable ChipErase";
            this.enableChipEraseToolStripMenuItem.Click += new global::System.EventHandler(this.enableChipEraseToolStripMenuItem_Click);
            base.AutoScaleMode = global::System.Windows.Forms.AutoScaleMode.None;
            this.BackColor = global::System.Drawing.SystemColors.Menu;
            base.ClientSize = new global::System.Drawing.Size(475, 474);
            base.Controls.Add(this.pbar);
            base.Controls.Add(this.MsgOut);
            base.Controls.Add(this.bt_read);
            base.Controls.Add(this.bt_program);
            base.Controls.Add(this.bt_erase);
            base.Controls.Add(this.bt_load);
            base.Controls.Add(this.bt_view);
            base.Controls.Add(this.bt_resume);
            base.Controls.Add(this.bt_halt);
            base.Controls.Add(this.bt_auto);
            base.Controls.Add(this.menuStrip1);
            this.Font = new global::System.Drawing.Font("Symbol", 9f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 2);
            base.FormBorderStyle = global::System.Windows.Forms.FormBorderStyle.FixedSingle;
            base.HelpButton = true;
            base.Icon = (global::System.Drawing.Icon)resources.GetObject("$this.Icon");
            base.MainMenuStrip = this.menuStrip1;
            base.Margin = new global::System.Windows.Forms.Padding(2);
            base.MaximizeBox = false;
            base.Name = "Main";
            this.Text = "G-Writer v0.01";
            base.Load += new global::System.EventHandler(this.Main_Load);
            base.KeyUp += new global::System.Windows.Forms.KeyEventHandler(this.Main_KeyUp);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            base.ResumeLayout(false);
            base.PerformLayout();
        }

        // Token: 0x04000102 RID: 258
        private global::System.ComponentModel.IContainer components;

        // Token: 0x04000103 RID: 259
        private global::System.Windows.Forms.MenuStrip menuStrip1;

        // Token: 0x04000104 RID: 260
        private global::System.Windows.Forms.ToolStripMenuItem openToolStripMenuItem;

        // Token: 0x04000105 RID: 261
        private global::System.Windows.Forms.ToolStripMenuItem openToolStripMenuItem1;

        // Token: 0x04000106 RID: 262
        private global::System.Windows.Forms.ToolStripMenuItem saveToolStripMenuItem;

        // Token: 0x04000107 RID: 263
        private global::System.Windows.Forms.ToolStripMenuItem genBinaryToolStripMenuItem;

        // Token: 0x04000108 RID: 264
        private global::System.Windows.Forms.ToolStripMenuItem openPatition1ToolStripMenuItem;

        // Token: 0x04000109 RID: 265
        private global::System.Windows.Forms.ToolStripMenuItem openPatition2ToolStripMenuItem;

        // Token: 0x0400010A RID: 266
        private global::System.Windows.Forms.ToolStripMenuItem viewProgramBufferToolStripMenuItem;

        // Token: 0x0400010B RID: 267
        private global::System.Windows.Forms.ToolStripMenuItem runToolStripMenuItem;

        // Token: 0x0400010C RID: 268
        private global::System.Windows.Forms.ToolStripMenuItem sendUserCommandToolStripMenuItem;

        // Token: 0x0400010D RID: 269
        private global::System.Windows.Forms.ToolStripMenuItem optionToolStripMenuItem;

        // Token: 0x0400010E RID: 270
        private global::System.Windows.Forms.ToolStripMenuItem steupToolStripMenuItem;

        // Token: 0x0400010F RID: 271
        private global::System.Windows.Forms.ToolStripMenuItem enableSRProtectToolStripMenuItem;

        // Token: 0x04000110 RID: 272
        private global::System.Windows.Forms.ToolStripMenuItem enableDualPatitionToolStripMenuItem;

        // Token: 0x04000111 RID: 273
        private global::System.Windows.Forms.ToolStripMenuItem enableFE2PToolStripMenuItem;

        // Token: 0x04000112 RID: 274
        private global::System.Windows.Forms.ToolStripMenuItem helpToolStripMenuItem;

        // Token: 0x04000113 RID: 275
        private global::System.Windows.Forms.ToolStripMenuItem Help_Info;

        // Token: 0x04000114 RID: 276
        private global::System.Windows.Forms.Button bt_auto;

        // Token: 0x04000115 RID: 277
        private global::System.Windows.Forms.Button bt_halt;

        // Token: 0x04000116 RID: 278
        private global::System.Windows.Forms.Button bt_resume;

        // Token: 0x04000117 RID: 279
        private global::System.Windows.Forms.Button bt_view;

        // Token: 0x04000118 RID: 280
        private global::System.Windows.Forms.Button bt_read;

        // Token: 0x04000119 RID: 281
        private global::System.Windows.Forms.Button bt_program;

        // Token: 0x0400011A RID: 282
        private global::System.Windows.Forms.Button bt_erase;

        // Token: 0x0400011B RID: 283
        private global::System.Windows.Forms.Button bt_load;

        // Token: 0x0400011C RID: 284
        private global::System.Windows.Forms.RichTextBox MsgOut;

        // Token: 0x0400011D RID: 285
        private global::System.Windows.Forms.ProgressBar pbar;

        // Token: 0x0400011E RID: 286
        private global::System.Windows.Forms.ToolStripMenuItem generateToolStripMenuItem;

        // Token: 0x0400011F RID: 287
        private global::System.Windows.Forms.ToolStripMenuItem viewFlashMemoryToolStripMenuItem;

        // Token: 0x04000120 RID: 288
        private global::System.Windows.Forms.ToolStripMenuItem viewCompareToolStripMenuItem;

        // Token: 0x04000121 RID: 289
        private global::System.Windows.Forms.ToolStripMenuItem openBootToolStripMenuItem;

        // Token: 0x04000122 RID: 290
        private global::System.Windows.Forms.ToolStripMenuItem partitionSize252KBToolStripMenuItem;

        // Token: 0x04000123 RID: 291
        private global::System.Windows.Forms.ToolStripMenuItem partitionSize124KBToolStripMenuItem;

        // Token: 0x04000124 RID: 292
        private global::System.Windows.Forms.ToolStripMenuItem partitionSize508KBToolStripMenuItem;

        // Token: 0x04000125 RID: 293
        private global::System.Windows.Forms.ToolStripMenuItem bootFromPar1ToolStripMenuItem;

        // Token: 0x04000126 RID: 294
        private global::System.Windows.Forms.ToolStripMenuItem bootFromPar2ToolStripMenuItem;

        // Token: 0x04000127 RID: 295
        private global::System.Windows.Forms.ToolStripMenuItem jTAG10KToolStripMenuItem;

        // Token: 0x04000128 RID: 296
        private global::System.Windows.Forms.ToolStripMenuItem toolStripMenuItem1;

        // Token: 0x04000129 RID: 297
        private global::System.Windows.Forms.ToolStripMenuItem toolStripMenuItem2;

        // Token: 0x0400012A RID: 298
        private global::System.Windows.Forms.ToolStripMenuItem enableChipEraseToolStripMenuItem;
    }
}
