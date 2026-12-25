using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace G_Writer
{
    // Token: 0x0200000E RID: 14
    public partial class View : Form
    {
        // Token: 0x0600015B RID: 347 RVA: 0x00012AAF File Offset: 0x00010CAF
        public View(byte[] hex)
        {
            this.InitializeComponent();
            Main main = (Main)base.Owner;
            this.hexBox1.ByteData = hex;
        }

        // Token: 0x0600015C RID: 348 RVA: 0x00012AD5 File Offset: 0x00010CD5
        private void hexBox1_Click(object sender, EventArgs e)
        {
        }

        // Token: 0x0600015D RID: 349 RVA: 0x00012AD7 File Offset: 0x00010CD7
        private void hexBox1_MouseMove(object sender, MouseEventArgs e)
        {
            this.SetShow();
        }

        // Token: 0x0600015E RID: 350 RVA: 0x00012AE0 File Offset: 0x00010CE0
        private void SetShow()
        {
            this.label1.Text = string.Concat(new string[]
            {
                "position: 0x",
                this.hexBox1.SelectedDataIndex.ToString("x"),
                "  select start position: 0x",
                this.hexBox1.SelectionStartIndex.ToString("x"),
                "  select stop position: 0x",
                this.hexBox1.SelectionEndIndex.ToString("x")
            });
        }
    }
}
