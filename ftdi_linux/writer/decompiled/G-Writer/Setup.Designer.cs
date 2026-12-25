namespace G_Writer
{
    // Token: 0x0200000B RID: 11
    public partial class Setup : global::System.Windows.Forms.Form
    {
        // Token: 0x06000141 RID: 321 RVA: 0x00010899 File Offset: 0x0000EA99
        protected override void Dispose(bool disposing)
        {
            if (disposing && this.components != null)
            {
                this.components.Dispose();
            }
            base.Dispose(disposing);
        }

        // Token: 0x06000142 RID: 322 RVA: 0x000108B8 File Offset: 0x0000EAB8
        private void InitializeComponent()
        {
            global::System.ComponentModel.ComponentResourceManager resources = new global::System.ComponentModel.ComponentResourceManager(typeof(global::G_Writer.Setup));
            this.sel_usb_path = new global::System.Windows.Forms.CheckBox();
            this.button1 = new global::System.Windows.Forms.Button();
            this.dg = new global::System.Windows.Forms.DataGridView();
            this.item = new global::System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Value = new global::System.Windows.Forms.DataGridViewTextBoxColumn();
            this.force_def_flash = new global::System.Windows.Forms.CheckBox();
            ((global::System.ComponentModel.ISupportInitialize)this.dg).BeginInit();
            base.SuspendLayout();
            this.sel_usb_path.AutoSize = true;
            this.sel_usb_path.Location = new global::System.Drawing.Point(33, 37);
            this.sel_usb_path.Margin = new global::System.Windows.Forms.Padding(4, 5, 4, 5);
            this.sel_usb_path.Name = "sel_usb_path";
            this.sel_usb_path.Size = new global::System.Drawing.Size(181, 23);
            this.sel_usb_path.TabIndex = 0;
            this.sel_usb_path.Text = "Select USB mode";
            this.sel_usb_path.UseVisualStyleBackColor = true;
            this.sel_usb_path.CheckedChanged += new global::System.EventHandler(this.sel_usb_path_CheckedChanged);
            this.button1.Location = new global::System.Drawing.Point(489, 25);
            this.button1.Margin = new global::System.Windows.Forms.Padding(4, 5, 4, 5);
            this.button1.Name = "button1";
            this.button1.Size = new global::System.Drawing.Size(112, 35);
            this.button1.TabIndex = 1;
            this.button1.Text = "add";
            this.button1.UseVisualStyleBackColor = true;
            this.button1.Click += new global::System.EventHandler(this.button1_Click);
            this.dg.AllowUserToAddRows = false;
            this.dg.AllowUserToDeleteRows = false;
            this.dg.AllowUserToResizeColumns = false;
            this.dg.AllowUserToResizeRows = false;
            this.dg.ColumnHeadersHeightSizeMode = global::System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dg.Columns.AddRange(new global::System.Windows.Forms.DataGridViewColumn[] { this.item, this.Value });
            this.dg.Location = new global::System.Drawing.Point(33, 82);
            this.dg.Margin = new global::System.Windows.Forms.Padding(4, 5, 4, 5);
            this.dg.MultiSelect = false;
            this.dg.Name = "dg";
            this.dg.RowHeadersWidth = 51;
            this.dg.RowTemplate.Height = 23;
            this.dg.SelectionMode = global::System.Windows.Forms.DataGridViewSelectionMode.CellSelect;
            this.dg.Size = new global::System.Drawing.Size(544, 576);
            this.dg.TabIndex = 2;
            this.item.HeaderText = "item";
            this.item.MinimumWidth = 6;
            this.item.Name = "item";
            this.item.ReadOnly = true;
            this.item.Resizable = global::System.Windows.Forms.DataGridViewTriState.False;
            this.item.SortMode = global::System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.item.Width = 120;
            this.Value.HeaderText = "Value";
            this.Value.MinimumWidth = 6;
            this.Value.Name = "Value";
            this.Value.Resizable = global::System.Windows.Forms.DataGridViewTriState.False;
            this.Value.SortMode = global::System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.Value.Width = 200;
            this.force_def_flash.AutoSize = true;
            this.force_def_flash.Location = new global::System.Drawing.Point(237, 37);
            this.force_def_flash.Margin = new global::System.Windows.Forms.Padding(4, 5, 4, 5);
            this.force_def_flash.Name = "force_def_flash";
            this.force_def_flash.Size = new global::System.Drawing.Size(221, 23);
            this.force_def_flash.TabIndex = 3;
            this.force_def_flash.Text = "Force Default FLASH";
            this.force_def_flash.UseVisualStyleBackColor = true;
            this.force_def_flash.CheckedChanged += new global::System.EventHandler(this.force_def_flash_CheckedChanged);
            base.AutoScaleDimensions = new global::System.Drawing.SizeF(9f, 18f);
            base.AutoScaleMode = global::System.Windows.Forms.AutoScaleMode.Font;
            base.ClientSize = new global::System.Drawing.Size(630, 674);
            base.Controls.Add(this.force_def_flash);
            base.Controls.Add(this.dg);
            base.Controls.Add(this.button1);
            base.Controls.Add(this.sel_usb_path);
            base.FormBorderStyle = global::System.Windows.Forms.FormBorderStyle.FixedSingle;
            base.Icon = (global::System.Drawing.Icon)resources.GetObject("$this.Icon");
            base.Margin = new global::System.Windows.Forms.Padding(4, 5, 4, 5);
            base.MaximizeBox = false;
            base.Name = "Setup";
            this.Text = "Setup";
            ((global::System.ComponentModel.ISupportInitialize)this.dg).EndInit();
            base.ResumeLayout(false);
            base.PerformLayout();
        }

        // Token: 0x04000180 RID: 384
        private global::System.ComponentModel.IContainer components;

        // Token: 0x04000181 RID: 385
        private global::System.Windows.Forms.CheckBox sel_usb_path;

        // Token: 0x04000182 RID: 386
        private global::System.Windows.Forms.Button button1;

        // Token: 0x04000183 RID: 387
        private global::System.Windows.Forms.DataGridView dg;

        // Token: 0x04000184 RID: 388
        private global::System.Windows.Forms.DataGridViewTextBoxColumn item;

        // Token: 0x04000185 RID: 389
        private global::System.Windows.Forms.DataGridViewTextBoxColumn Value;

        // Token: 0x04000186 RID: 390
        private global::System.Windows.Forms.CheckBox force_def_flash;
    }
}
