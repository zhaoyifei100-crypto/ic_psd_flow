using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace G_Writer
{
    // Token: 0x02000002 RID: 2
    public partial class CompareView : Form
    {
        // Token: 0x06000001 RID: 1 RVA: 0x00002050 File Offset: 0x00000250
        public CompareView(byte[] hex1, byte[] hex2)
        {
            this.InitializeComponent();
            Main main = (Main)base.Owner;
            this.hexBox1.ByteData = hex1;
            this.hexBox2.ByteData = hex2;
        }

        // Token: 0x06000002 RID: 2 RVA: 0x00002082 File Offset: 0x00000282
        private void hexBox1_Click(object sender, EventArgs e)
        {
        }

        // Token: 0x06000003 RID: 3 RVA: 0x00002084 File Offset: 0x00000284
        private void hexBox1_MouseMove(object sender, MouseEventArgs e)
        {
            this.hexBox2.TopLineStartIndex = this.hexBox1.TopLineStartIndex;
            this.hexBox2.SelectedDataIndex = this.hexBox1.SelectedDataIndex;
            this.SetShow();
        }

        // Token: 0x06000004 RID: 4 RVA: 0x000020B8 File Offset: 0x000002B8
        private void hexBox2_Click(object sender, EventArgs e)
        {
        }

        // Token: 0x06000005 RID: 5 RVA: 0x000020BA File Offset: 0x000002BA
        private void hexBox2_MouseMove(object sender, MouseEventArgs e)
        {
            this.hexBox1.TopLineStartIndex = this.hexBox2.TopLineStartIndex;
            this.hexBox1.SelectedDataIndex = this.hexBox2.SelectedDataIndex;
            this.SetShow();
        }

        // Token: 0x06000006 RID: 6 RVA: 0x000020F0 File Offset: 0x000002F0
        private void SetShow()
        {
            this.idx = this.hexBox1.SelectedDataIndex;
            this.label1.Text = string.Concat(new string[]
            {
                "position: 0x",
                this.hexBox1.SelectedDataIndex.ToString("x"),
                "  first value = 0x",
                this.hexBox1.ByteData[this.hexBox1.SelectionStartIndex].ToString("X2"),
                "  second value = 0x",
                this.hexBox2.ByteData[this.hexBox1.SelectionEndIndex].ToString("X2")
            });
        }

        // Token: 0x06000007 RID: 7 RVA: 0x000021A8 File Offset: 0x000003A8
        private void button1_Click(object sender, EventArgs e)
        {
            for (int i = this.idx + 1; i < 524288; i++)
            {
                if (this.hexBox1.ByteData[i] != this.hexBox2.ByteData[i])
                {
                    this.hexBox1.SelectedDataIndex = i;
                    this.hexBox2.SelectedDataIndex = i;
                    int position = i / 16;
                    if (position > 32768)
                    {
                        position = 32768;
                    }
                    this.hexBox1.TopLineStartIndex = (this.hexBox2.TopLineStartIndex = position);
                    this.idx = i;
                    return;
                }
            }
        }

        // Token: 0x06000008 RID: 8 RVA: 0x00002238 File Offset: 0x00000438
        private void button2_Click(object sender, EventArgs e)
        {
            if (this.idx > 0)
            {
                for (int i = this.idx - 1; i >= 0; i--)
                {
                    if (this.hexBox1.ByteData[i] != this.hexBox2.ByteData[i])
                    {
                        this.hexBox1.SelectedDataIndex = i;
                        this.hexBox2.SelectedDataIndex = i;
                        int position = i / 16;
                        if (position > 32768)
                        {
                            position = 32768;
                        }
                        this.hexBox1.TopLineStartIndex = (this.hexBox2.TopLineStartIndex = position);
                        this.idx = i;
                        return;
                    }
                }
            }
        }

        // Token: 0x04000001 RID: 1
        private int idx;
    }
}
