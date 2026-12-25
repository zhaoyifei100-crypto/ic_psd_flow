using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace G_Writer
{
    // Token: 0x0200000D RID: 13
    public partial class UserCommand : Form
    {
        // Token: 0x06000151 RID: 337 RVA: 0x00011A58 File Offset: 0x0000FC58
        public void InitializeTbl()
        {
            this.tb.Text = "Mark:\r\n";
            RichTextBox richTextBox = this.tb;
            richTextBox.Text += "halt, none\r\n";
            RichTextBox richTextBox2 = this.tb;
            richTextBox2.Text += "resume, none\r\n";
            RichTextBox richTextBox3 = this.tb;
            richTextBox3.Text += "dis_xip, none\r\n";
            RichTextBox richTextBox4 = this.tb;
            richTextBox4.Text += "ena_xip, none\r\n";
            RichTextBox richTextBox5 = this.tb;
            richTextBox5.Text += "cs_hold, none\r\n";
            RichTextBox richTextBox6 = this.tb;
            richTextBox6.Text += "cs_release, none\r\n";
            RichTextBox richTextBox7 = this.tb;
            richTextBox7.Text += "tx, byte\r\n";
            RichTextBox richTextBox8 = this.tb;
            richTextBox8.Text += "rx, byte(read back)\r\n";
            RichTextBox richTextBox9 = this.tb;
            richTextBox9.Text += "sleep, integer(ms)\r\n";
            for (int i = 0; i < 1024; i++)
            {
                this.dg.Rows.Add();
                this.dg.Rows[i].Cells[0].Value = i.ToString();
            }
        }

        // Token: 0x06000152 RID: 338 RVA: 0x00011BB1 File Offset: 0x0000FDB1
        public UserCommand()
        {
            this.InitializeComponent();
            this.InitializeTbl();
            this.main = Main.Main_Form;
            Console.WriteLine(this.main.Mcu.FLASH_ID.ToString());
        }

        // Token: 0x06000153 RID: 339 RVA: 0x00011BEC File Offset: 0x0000FDEC
        private bool run_cmd(string cmd, ref string value)
        {
            uint num = <PrivateImplementationDetails>.ComputeStringHash(cmd);
            if (num <= 2260327609U)
            {
                if (num <= 1363500993U)
                {
                    if (num != 989280377U)
                    {
                        if (num == 1363500993U)
                        {
                            if (cmd == "tx")
                            {
                                byte data = 0;
                                if (!byte.TryParse(value, NumberStyles.HexNumber, null, out data))
                                {
                                    return false;
                                }
                                if (this.main.Mcu.flash_set_dir(true) < 0)
                                {
                                    return false;
                                }
                                if (this.main.Mcu.flash_tx(data) < 0)
                                {
                                    return false;
                                }
                                return true;
                            }
                        }
                    }
                    else if (cmd == "cs_release")
                    {
                        if (this.main.Mcu.flash_cs_release() < 0)
                        {
                            return false;
                        }
                        return true;
                    }
                }
                else if (num != 1431597207U)
                {
                    if (num == 2260327609U)
                    {
                        if (cmd == "cs_hold")
                        {
                            if (this.main.Mcu.flash_cs_hold() < 0)
                            {
                                return false;
                            }
                            return true;
                        }
                    }
                }
                else if (cmd == "rx")
                {
                    byte tmp = 0;
                    if (this.main.Mcu.flash_set_dir(false) < 0)
                    {
                        return false;
                    }
                    if (this.main.Mcu.flash_tx(0) < 0)
                    {
                        return false;
                    }
                    if (this.main.Mcu.flash_rx(ref tmp) < 0)
                    {
                        return false;
                    }
                    value = tmp.ToString("X2");
                    return true;
                }
            }
            else if (num <= 3532781543U)
            {
                if (num != 2313861896U)
                {
                    if (num == 3532781543U)
                    {
                        if (cmd == "ena_xip")
                        {
                            if (this.main.Mcu.flash_enable_xip() < 0)
                            {
                                return false;
                            }
                            return true;
                        }
                    }
                }
                else if (cmd == "sleep")
                {
                    int time = 0;
                    if (int.TryParse(value, out time))
                    {
                        Thread.Sleep(time);
                        return true;
                    }
                    return false;
                }
            }
            else if (num != 3904824570U)
            {
                if (num != 4201703921U)
                {
                    if (num == 4281967466U)
                    {
                        if (cmd == "resume")
                        {
                            if (this.main.Mcu.riscv_resume(true) < 0)
                            {
                                return false;
                            }
                            return true;
                        }
                    }
                }
                else if (cmd == "dis_xip")
                {
                    if (this.main.Mcu.flash_disable_xip() < 0)
                    {
                        return false;
                    }
                    return true;
                }
            }
            else if (cmd == "halt")
            {
                this.main.Mcu.gsv_bus.jtag_reset();
                if (this.main.Mcu.examine() < 0)
                {
                    return false;
                }
                return true;
            }
            return false;
        }

        // Token: 0x06000154 RID: 340 RVA: 0x00011E98 File Offset: 0x00010098
        private void run(object para)
        {
            int i = 0;
            while (i < 1024 && this.dg.Rows[i].Cells[1].Value != null && this.dg.Rows[i].Cells[1].Value.ToString().Replace(" ", "") != "")
            {
                this.dg.Rows[i].Selected = true;
                string value = "";
                if (this.dg.Rows[i].Cells[2].Value != null && this.dg.Rows[i].Cells[2].Value.ToString().Replace(" ", "") != "")
                {
                    value = this.dg.Rows[i].Cells[2].Value.ToString().Replace(" ", "");
                }
                if (!this.run_cmd(this.dg.Rows[i].Cells[1].Value.ToString().Replace(" ", ""), ref value))
                {
                    break;
                }
                if (this.dg.Rows[i].Cells[1].Value.ToString().Replace(" ", "") == "rx")
                {
                    if (this.dg.Rows[i].Cells[2].Value == null)
                    {
                        this.dg.Rows[i].Cells[2].Style.ForeColor = Color.Blue;
                    }
                    else if (this.dg.Rows[i].Cells[2].Value.ToString() == value)
                    {
                        this.dg.Rows[i].Cells[2].Style.ForeColor = Color.Blue;
                    }
                    else
                    {
                        this.dg.Rows[i].Cells[2].Style.ForeColor = Color.Red;
                    }
                    this.dg.Rows[i].Cells[2].Value = value;
                }
                this.dg.Rows[i].Selected = false;
                i++;
            }
        }

        // Token: 0x06000155 RID: 341 RVA: 0x00012174 File Offset: 0x00010374
        private void button1_Click(object sender, EventArgs e)
        {
            Control.CheckForIllegalCrossThreadCalls = false;
            new Thread(new ParameterizedThreadStart(this.run)).Start(this);
        }

        // Token: 0x06000156 RID: 342 RVA: 0x00012193 File Offset: 0x00010393
        private string convert(object para)
        {
            if (para != null)
            {
                return para.ToString();
            }
            return "";
        }

        // Token: 0x06000157 RID: 343 RVA: 0x000121A4 File Offset: 0x000103A4
        private void button4_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "macro（*.txt）|*.txt";
            sfd.FilterIndex = 1;
            sfd.RestoreDirectory = true;
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                FileStream fileStream = new FileStream(sfd.FileName.ToString(), FileMode.Create, FileAccess.ReadWrite);
                StreamWriter sw = new StreamWriter(fileStream);
                for (int i = 0; i < 1024; i++)
                {
                    string line = string.Concat(new string[]
                    {
                        this.convert(this.dg.Rows[i].Cells[0].Value),
                        "    , ",
                        this.convert(this.dg.Rows[i].Cells[1].Value),
                        "    , ",
                        this.convert(this.dg.Rows[i].Cells[2].Value),
                        "    , ",
                        this.convert(this.dg.Rows[i].Cells[3].Value),
                        "    , "
                    });
                    sw.WriteLine(line);
                }
                fileStream.Close();
            }
        }

        // Token: 0x06000158 RID: 344 RVA: 0x000122F0 File Offset: 0x000104F0
        private void button3_Click(object sender, EventArgs e)
        {
            OpenFileDialog sfd = new OpenFileDialog();
            sfd.Filter = "macro（*.txt）|*.txt";
            sfd.FilterIndex = 1;
            sfd.RestoreDirectory = true;
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                FileStream fileStream = new FileStream(sfd.FileName, FileMode.Open, FileAccess.Read);
                StreamReader rd = new StreamReader(fileStream);
                this.dg.Rows.Clear();
                for (int i = 0; i < 1024; i++)
                {
                    this.dg.Rows.Add();
                    this.dg.Rows[i].Cells[0].Value = i.ToString();
                    this.dg.Rows[i].Cells[1].Value = null;
                    this.dg.Rows[i].Cells[2].Value = null;
                    this.dg.Rows[i].Cells[3].Value = null;
                }
                for (int j = 0; j < 1024; j++)
                {
                    string line = rd.ReadLine();
                    if (line == null)
                    {
                        break;
                    }
                    this.dg.Rows[j].Cells[0].Value = j.ToString();
                    string[] para = new string[128];
                    para = line.Split(new char[] { ',' });
                    try
                    {
                        string cmd = para[1].Replace(" ", "");
                        string value = para[2].Replace(" ", "");
                        string comment = para[3];
                        this.dg.Rows[j].Cells[1].Value = cmd;
                        this.dg.Rows[j].Cells[2].Value = value;
                        this.dg.Rows[j].Cells[3].Value = comment;
                    }
                    catch
                    {
                        break;
                    }
                }
                fileStream.Close();
            }
        }

        // Token: 0x0400018B RID: 395
        private Main main;

        // Token: 0x0200002D RID: 45
        public class user_cmd
        {
            // Token: 0x040002C7 RID: 711
            public int idx;

            // Token: 0x040002C8 RID: 712
            public string action;

            // Token: 0x040002C9 RID: 713
            public byte value;

            // Token: 0x040002CA RID: 714
            public string comment;
        }
    }
}
