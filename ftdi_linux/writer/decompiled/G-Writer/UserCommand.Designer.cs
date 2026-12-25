namespace G_Writer
{
    // Token: 0x0200000D RID: 13
    public partial class UserCommand : global::System.Windows.Forms.Form
    {
        // Token: 0x06000159 RID: 345 RVA: 0x0001252C File Offset: 0x0001072C
        protected override void Dispose(bool disposing)
        {
            if (disposing && this.components != null)
            {
                this.components.Dispose();
            }
            base.Dispose(disposing);
        }

        // Token: 0x0600015A RID: 346 RVA: 0x0001254C File Offset: 0x0001074C
        private void InitializeComponent()
        {
            global::System.ComponentModel.ComponentResourceManager resources = new global::System.ComponentModel.ComponentResourceManager(typeof(global::G_Writer.UserCommand));
            this.dg = new global::System.Windows.Forms.DataGridView();
            this.Index = new global::System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Action = new global::System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Value = new global::System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Comment = new global::System.Windows.Forms.DataGridViewTextBoxColumn();
            this.button1 = new global::System.Windows.Forms.Button();
            this.button2 = new global::System.Windows.Forms.Button();
            this.button3 = new global::System.Windows.Forms.Button();
            this.button4 = new global::System.Windows.Forms.Button();
            this.tb = new global::System.Windows.Forms.RichTextBox();
            ((global::System.ComponentModel.ISupportInitialize)this.dg).BeginInit();
            base.SuspendLayout();
            this.dg.ColumnHeadersHeightSizeMode = global::System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dg.Columns.AddRange(new global::System.Windows.Forms.DataGridViewColumn[] { this.Index, this.Action, this.Value, this.Comment });
            this.dg.Location = new global::System.Drawing.Point(12, 12);
            this.dg.Name = "dg";
            this.dg.RowTemplate.Height = 23;
            this.dg.Size = new global::System.Drawing.Size(485, 456);
            this.dg.TabIndex = 0;
            this.Index.HeaderText = "idx";
            this.Index.Name = "Index";
            this.Index.ReadOnly = true;
            this.Index.SortMode = global::System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.Index.Width = 40;
            this.Action.HeaderText = "Action";
            this.Action.Name = "Action";
            this.Action.SortMode = global::System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.Value.HeaderText = "Value";
            this.Value.Name = "Value";
            this.Value.SortMode = global::System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.Value.Width = 80;
            this.Comment.HeaderText = "Comment";
            this.Comment.Name = "Comment";
            this.Comment.Width = 200;
            this.button1.Location = new global::System.Drawing.Point(519, 22);
            this.button1.Name = "button1";
            this.button1.Size = new global::System.Drawing.Size(75, 23);
            this.button1.TabIndex = 1;
            this.button1.Text = "Run";
            this.button1.UseVisualStyleBackColor = true;
            this.button1.Click += new global::System.EventHandler(this.button1_Click);
            this.button2.Location = new global::System.Drawing.Point(519, 63);
            this.button2.Name = "button2";
            this.button2.Size = new global::System.Drawing.Size(75, 23);
            this.button2.TabIndex = 2;
            this.button2.Text = "Step Run";
            this.button2.UseVisualStyleBackColor = true;
            this.button3.Location = new global::System.Drawing.Point(519, 104);
            this.button3.Name = "button3";
            this.button3.Size = new global::System.Drawing.Size(75, 23);
            this.button3.TabIndex = 3;
            this.button3.Text = "Load Macro";
            this.button3.UseVisualStyleBackColor = true;
            this.button3.Click += new global::System.EventHandler(this.button3_Click);
            this.button4.Location = new global::System.Drawing.Point(519, 147);
            this.button4.Name = "button4";
            this.button4.Size = new global::System.Drawing.Size(75, 23);
            this.button4.TabIndex = 4;
            this.button4.Text = "Save Macro";
            this.button4.UseVisualStyleBackColor = true;
            this.button4.Click += new global::System.EventHandler(this.button4_Click);
            this.tb.Font = new global::System.Drawing.Font("Arial Narrow", 12f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.tb.Location = new global::System.Drawing.Point(503, 202);
            this.tb.Name = "tb";
            this.tb.ReadOnly = true;
            this.tb.Size = new global::System.Drawing.Size(141, 266);
            this.tb.TabIndex = 5;
            this.tb.Text = "";
            base.AutoScaleDimensions = new global::System.Drawing.SizeF(6f, 12f);
            base.AutoScaleMode = global::System.Windows.Forms.AutoScaleMode.Font;
            base.ClientSize = new global::System.Drawing.Size(656, 480);
            base.Controls.Add(this.tb);
            base.Controls.Add(this.button4);
            base.Controls.Add(this.button3);
            base.Controls.Add(this.button2);
            base.Controls.Add(this.button1);
            base.Controls.Add(this.dg);
            this.Cursor = global::System.Windows.Forms.Cursors.IBeam;
            base.FormBorderStyle = global::System.Windows.Forms.FormBorderStyle.FixedSingle;
            base.Icon = (global::System.Drawing.Icon)resources.GetObject("$this.Icon");
            base.MaximizeBox = false;
            base.Name = "UserCommand";
            this.Text = "UserCommand";
            ((global::System.ComponentModel.ISupportInitialize)this.dg).EndInit();
            base.ResumeLayout(false);
        }

        // Token: 0x0400018C RID: 396
        private global::System.ComponentModel.IContainer components;

        // Token: 0x0400018D RID: 397
        private global::System.Windows.Forms.DataGridView dg;

        // Token: 0x0400018E RID: 398
        private global::System.Windows.Forms.DataGridViewTextBoxColumn Index;

        // Token: 0x0400018F RID: 399
        private global::System.Windows.Forms.DataGridViewTextBoxColumn Action;

        // Token: 0x04000190 RID: 400
        private global::System.Windows.Forms.DataGridViewTextBoxColumn Value;

        // Token: 0x04000191 RID: 401
        private global::System.Windows.Forms.DataGridViewTextBoxColumn Comment;

        // Token: 0x04000192 RID: 402
        private global::System.Windows.Forms.Button button1;

        // Token: 0x04000193 RID: 403
        private global::System.Windows.Forms.Button button2;

        // Token: 0x04000194 RID: 404
        private global::System.Windows.Forms.Button button3;

        // Token: 0x04000195 RID: 405
        private global::System.Windows.Forms.Button button4;

        // Token: 0x04000196 RID: 406
        private global::System.Windows.Forms.RichTextBox tb;
    }
}
