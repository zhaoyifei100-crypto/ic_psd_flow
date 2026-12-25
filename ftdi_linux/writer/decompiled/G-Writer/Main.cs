using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using FTD2XX_NET;
using G_Writer.Properties;
using Newtonsoft.Json;

namespace G_Writer
{
    // Token: 0x02000008 RID: 8
    public partial class Main : Form
    {
        // Token: 0x06000082 RID: 130 RVA: 0x000064E8 File Offset: 0x000046E8
        public int reset_jtag()
        {
            if (this.Mcu == null || !this.Mcu.gsv_bus.myFtdiDevice.IsOpen)
            {
                this.Mcu = new riscv(this.g_jtag_slow ? 100000U : 0U);
            }
            uint id = 0U;
            if (this.Mcu.gsv_bus.myFtdiDevice.GetDeviceID(ref id) != FTDI.FT_STATUS.FT_OK)
            {
                this.Mcu = new riscv(this.g_jtag_slow ? 100000U : 0U);
            }
            if (!this.Mcu.gsv_bus.myFtdiDevice.IsOpen)
            {
                return -1;
            }
            this.Mcu.gsv_bus.jtag_reset();
            if (this.Mcu.gsv_bus.riscv_read_idcode() < 0)
            {
                return -1;
            }
            return this.Mcu.examine();
        }

        // Token: 0x06000083 RID: 131 RVA: 0x000065B0 File Offset: 0x000047B0
        public Main()
        {
            this.InitializeComponent();
            this.Text = "G-Writer v1.00";
            this.bt_auto.Enabled = false;
            this.bt_program.Enabled = false;
            this.load_config();
            this.Mcu = new riscv(this.g_jtag_slow ? 100000U : 0U);
            if (!this.g_sel_usb_path)
            {
                RichTextBox msgOut = this.MsgOut;
                msgOut.Text = msgOut.Text + this.Mcu.info + "\r\n";
            }
            else
            {
                this.cdc = new usb_cdc();
                if (this.cdc._port != null)
                {
                    if (this.cdc._port.IsOpen)
                    {
                        RichTextBox msgOut2 = this.MsgOut;
                        msgOut2.Text += "usbc_cdc connected\r\n";
                    }
                    else
                    {
                        RichTextBox msgOut3 = this.MsgOut;
                        msgOut3.Text += "usbc_cdc not connected\r\n";
                    }
                }
                else
                {
                    RichTextBox msgOut4 = this.MsgOut;
                    msgOut4.Text += "usb device not connected\r\n";
                }
            }
            Main.Main_Form = this;
        }

        // Token: 0x06000084 RID: 132 RVA: 0x0000672C File Offset: 0x0000492C
        public void load_config()
        {
            FileStream fileStream = new FileStream("./inc", FileMode.OpenOrCreate, FileAccess.Read);
            string[] tbl = new StreamReader(fileStream).ReadLine().Split(new char[] { '，' });
            if (tbl[0] == "1")
            {
                this.g_enable_sr_protect = true;
            }
            else
            {
                this.g_enable_sr_protect = false;
            }
            if (tbl[1] == "1")
            {
                this.g_enable_fe2p = true;
            }
            else
            {
                this.g_enable_fe2p = false;
            }
            if (tbl[2] == "1")
            {
                this.g_enable_dual_partition = true;
            }
            else
            {
                this.g_enable_dual_partition = false;
            }
            if (tbl[3] == "2")
            {
                this.g_sel_partition_size = 2;
            }
            else if (tbl[3] == "1")
            {
                this.g_sel_partition_size = 1;
            }
            else
            {
                this.g_sel_partition_size = 0;
            }
            if (tbl[4] == "1")
            {
                this.g_boot_from_p1 = true;
            }
            else
            {
                this.g_boot_from_p1 = false;
            }
            if (tbl[5] == "1")
            {
                this.g_sel_usb_path = true;
            }
            else
            {
                this.g_sel_usb_path = false;
            }
            if (tbl[6] == "1")
            {
                this.g_force_def_flash = true;
            }
            else
            {
                this.g_force_def_flash = false;
            }
            Console.WriteLine(string.Concat(new string[]
            {
                tbl[0],
                "|",
                tbl[1],
                "|",
                tbl[2],
                "|",
                tbl[3],
                "|",
                tbl[4],
                "|",
                tbl[5],
                "|",
                tbl[6],
                "|"
            }));
            fileStream.Close();
            if (!this.g_enable_sr_protect)
            {
                this.enableSRProtectToolStripMenuItem.Image = null;
            }
            else
            {
                this.enableSRProtectToolStripMenuItem.Image = Resources.onoff;
            }
            if (!this.g_enable_dual_partition)
            {
                this.enableDualPatitionToolStripMenuItem.Image = null;
            }
            else
            {
                this.enableDualPatitionToolStripMenuItem.Image = Resources.onoff;
            }
            if (!this.g_enable_fe2p)
            {
                this.enableFE2PToolStripMenuItem.Image = null;
            }
            else
            {
                this.enableFE2PToolStripMenuItem.Image = Resources.onoff;
            }
            if (this.g_sel_partition_size == 2)
            {
                this.partitionSize508KBToolStripMenuItem.Image = Resources.onoff;
            }
            else
            {
                this.partitionSize508KBToolStripMenuItem.Image = null;
            }
            if (this.g_sel_partition_size == 1)
            {
                this.partitionSize124KBToolStripMenuItem.Image = Resources.onoff;
            }
            else
            {
                this.partitionSize124KBToolStripMenuItem.Image = null;
            }
            if (this.g_sel_partition_size == 0)
            {
                this.partitionSize252KBToolStripMenuItem.Image = Resources.onoff;
            }
            else
            {
                this.partitionSize252KBToolStripMenuItem.Image = null;
            }
            if (this.g_boot_from_p1)
            {
                this.bootFromPar1ToolStripMenuItem.Image = Resources.onoff;
                this.bootFromPar2ToolStripMenuItem.Image = null;
            }
            else
            {
                this.bootFromPar1ToolStripMenuItem.Image = null;
                this.bootFromPar2ToolStripMenuItem.Image = Resources.onoff;
            }
            if (this.g_sel_partition_size == 1)
            {
                this.flash_size = 262144U;
                return;
            }
            if (this.g_sel_partition_size == 2)
            {
                this.flash_size = 1048576U;
                return;
            }
            this.flash_size = 524288U;
        }

        // Token: 0x06000085 RID: 133 RVA: 0x00006A34 File Offset: 0x00004C34
        public void save_config()
        {
            StreamWriter streamWriter = new StreamWriter(new FileStream("./inc", FileMode.OpenOrCreate, FileAccess.Write));
            streamWriter.Flush();
            string a = "";
            if (this.g_enable_sr_protect)
            {
                a += "1，";
            }
            else
            {
                a += "0，";
            }
            if (this.g_enable_fe2p)
            {
                a += "1，";
            }
            else
            {
                a += "0，";
            }
            if (this.g_enable_dual_partition)
            {
                a += "1，";
            }
            else
            {
                a += "0，";
            }
            if (this.g_sel_partition_size == 2)
            {
                a += "2，";
            }
            else if (this.g_sel_partition_size == 1)
            {
                a += "1，";
            }
            else
            {
                a += "0，";
            }
            if (this.g_boot_from_p1)
            {
                a += "1，";
            }
            else
            {
                a += "0，";
            }
            if (this.g_sel_usb_path)
            {
                a += "1，";
            }
            else
            {
                a += "0，";
            }
            if (this.g_force_def_flash)
            {
                a += "1，";
            }
            else
            {
                a += "0，";
            }
            streamWriter.Write(a);
            streamWriter.Close();
        }

        // Token: 0x06000086 RID: 134 RVA: 0x00006B70 File Offset: 0x00004D70
        private void steupToolStripMenuItem_Click(object sender, EventArgs e)
        {
            new Setup
            {
                Owner = this
            }.Show();
        }

        // Token: 0x06000087 RID: 135 RVA: 0x00006B83 File Offset: 0x00004D83
        private void sendUserCommandToolStripMenuItem_Click(object sender, EventArgs e)
        {
            new UserCommand
            {
                Owner = this
            }.Show();
        }

        // Token: 0x06000088 RID: 136 RVA: 0x00006B96 File Offset: 0x00004D96
        private void enableSRProtectToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (this.g_enable_sr_protect)
            {
                this.g_enable_sr_protect = false;
                this.enableSRProtectToolStripMenuItem.Image = null;
            }
            else
            {
                this.g_enable_sr_protect = true;
                this.enableSRProtectToolStripMenuItem.Image = Resources.onoff;
            }
            this.save_config();
        }

        // Token: 0x06000089 RID: 137 RVA: 0x00006BD2 File Offset: 0x00004DD2
        private void enableFE2PToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (this.g_enable_fe2p)
            {
                this.g_enable_fe2p = false;
                this.enableFE2PToolStripMenuItem.Image = null;
            }
            else
            {
                this.g_enable_fe2p = true;
                this.enableFE2PToolStripMenuItem.Image = Resources.onoff;
            }
            this.save_config();
        }

        // Token: 0x0600008A RID: 138 RVA: 0x00006C0E File Offset: 0x00004E0E
        private void enableDualPatitionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (this.g_enable_dual_partition)
            {
                this.g_enable_dual_partition = false;
                this.enableDualPatitionToolStripMenuItem.Image = null;
            }
            else
            {
                this.g_enable_dual_partition = true;
                this.enableDualPatitionToolStripMenuItem.Image = Resources.onoff;
            }
            this.save_config();
        }

        // Token: 0x0600008B RID: 139 RVA: 0x00006C4C File Offset: 0x00004E4C
        private void bt_load_click(object sender, EventArgs e)
        {
            OpenFileDialog op = new OpenFileDialog();
            op.Filter = "(*.bin)|*.bin";
            if (op.ShowDialog() == DialogResult.OK)
            {
                string FilePath = op.FileName.ToString();
                string fileName = op.FileName;
                this.load_path = FilePath;
                RichTextBox msgOut = this.MsgOut;
                msgOut.Text = msgOut.Text + "load bin file " + this.load_path + "\r\n";
                this.readed = false;
                Control.CheckForIllegalCrossThreadCalls = false;
                new Thread(new ParameterizedThreadStart(this.mcu_init_program_buff)).Start(this);
            }
        }

        // Token: 0x0600008C RID: 140 RVA: 0x00006CD7 File Offset: 0x00004ED7
        private void bt_auto_Click(object sender, EventArgs e)
        {
            Control.CheckForIllegalCrossThreadCalls = false;
            new Thread(new ParameterizedThreadStart(this.mcu_auto)).Start(this);
        }

        // Token: 0x0600008D RID: 141 RVA: 0x00006CF6 File Offset: 0x00004EF6
        private void MsgOut_DoubleClick(object sender, EventArgs e)
        {
            this.MsgOut.Text = "";
        }

        // Token: 0x0600008E RID: 142 RVA: 0x00006D08 File Offset: 0x00004F08
        private void bt_halt_Click(object sender, EventArgs e)
        {
            Control.CheckForIllegalCrossThreadCalls = false;
            new Thread(new ParameterizedThreadStart(this.mcu_halt)).Start(this);
        }

        // Token: 0x0600008F RID: 143 RVA: 0x00006D27 File Offset: 0x00004F27
        private void bt_erase_Click(object sender, EventArgs e)
        {
            Control.CheckForIllegalCrossThreadCalls = false;
            new Thread(new ParameterizedThreadStart(this.mcu_erase)).Start(this);
        }

        // Token: 0x06000090 RID: 144 RVA: 0x00006D46 File Offset: 0x00004F46
        private void bt_resume_Click(object sender, EventArgs e)
        {
            Control.CheckForIllegalCrossThreadCalls = false;
            new Thread(new ParameterizedThreadStart(this.mcu_resume)).Start(this);
        }

        // Token: 0x06000091 RID: 145 RVA: 0x00006D65 File Offset: 0x00004F65
        private void bt_read_Click(object sender, EventArgs e)
        {
            Control.CheckForIllegalCrossThreadCalls = false;
            new Thread(new ParameterizedThreadStart(this.mcu_read)).Start(this);
        }

        // Token: 0x06000092 RID: 146 RVA: 0x00006D84 File Offset: 0x00004F84
        private void bt_view_Click(object sender, EventArgs e)
        {
            View view_single;
            if (this.readed)
            {
                view_single = new View(this.Mcu.flash_hex);
            }
            else
            {
                view_single = new View(this.Mcu.program_buff);
            }
            view_single.Owner = this;
            view_single.Show();
        }

        // Token: 0x06000093 RID: 147 RVA: 0x00006DCA File Offset: 0x00004FCA
        private void viewProgramBufferToolStripMenuItem_Click(object sender, EventArgs e)
        {
            new View(this.Mcu.program_buff)
            {
                Owner = this
            }.Show();
        }

        // Token: 0x06000094 RID: 148 RVA: 0x00006DE8 File Offset: 0x00004FE8
        private void viewFlashMemoryToolStripMenuItem_Click(object sender, EventArgs e)
        {
            new View(this.Mcu.flash_hex)
            {
                Owner = this
            }.Show();
        }

        // Token: 0x06000095 RID: 149 RVA: 0x00006E06 File Offset: 0x00005006
        private void bt_program_Click(object sender, EventArgs e)
        {
            Control.CheckForIllegalCrossThreadCalls = false;
            new Thread(new ParameterizedThreadStart(this.mcu_program)).Start(this);
        }

        // Token: 0x06000096 RID: 150 RVA: 0x00006E25 File Offset: 0x00005025
        private void Help_Info_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Copyright© 2022- GsCoolink \r\n \r\n www.gscoolink.com\r\n(tao.jiang@gscoolink.com)", "G-Writer Info (v1.00)");
        }

        // Token: 0x06000097 RID: 151 RVA: 0x00006E37 File Offset: 0x00005037
        private void viewCompareToolStripMenuItem_Click(object sender, EventArgs e)
        {
            new CompareView(this.Mcu.program_buff, this.Mcu.flash_hex)
            {
                Owner = this
            }.Show();
        }

        // Token: 0x06000098 RID: 152 RVA: 0x00006E60 File Offset: 0x00005060
        private void openToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            this.bt_load_click(sender, e);
        }

        // Token: 0x06000099 RID: 153 RVA: 0x00006E6C File Offset: 0x0000506C
        private void saveToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SaveFileDialog sv = new SaveFileDialog();
            sv.Filter = "(*.bin)|*.bin";
            if (sv.ShowDialog() == DialogResult.OK)
            {
                string FileName = sv.FileName;
                RichTextBox msgOut = this.MsgOut;
                msgOut.Text = msgOut.Text + "save flash bin file " + FileName + "\r\n";
                BinaryWriter binaryWriter = new BinaryWriter(new FileStream(FileName, FileMode.OpenOrCreate, FileAccess.Write));
                binaryWriter.Write(this.Mcu.flash_hex);
                binaryWriter.Close();
                this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
                this.MsgOut.ScrollToCaret();
            }
        }

        // Token: 0x0600009A RID: 154 RVA: 0x00006F04 File Offset: 0x00005104
        private void mcu_auto(object para)
        {
            if (this.run)
            {
                return;
            }
            Main main = (Main)para;
            this.success = false;
            this.bt_auto.Enabled = false;
            RichTextBox msgOut = this.MsgOut;
            msgOut.Text += "Auto Program Start: \r\n";
            this.mcu_halt(para);
            if (this.success)
            {
                this.mcu_erase(para);
            }
            if (this.success)
            {
                this.mcu_program(para);
            }
            if (this.success && !this.g_sel_usb_path)
            {
                this.mcu_verify(para);
            }
            if (this.enableSRProtectToolStripMenuItem.Image != null)
            {
                if (!this.g_sel_usb_path)
                {
                    this.Mcu.flash_disable_xip();
                    this.Mcu.flash_sr_protect(true);
                }
                else if (!this.cdc.wr_flashsr(124))
                {
                    RichTextBox msgOut2 = this.MsgOut;
                    msgOut2.Text += "set flash SR fail!\r\n";
                }
            }
            this.mcu_resume(para);
            DateTime now = DateTime.Now;
            string timer = string.Format("{0:T}", DateTime.Now);
            RichTextBox msgOut3 = this.MsgOut;
            msgOut3.Text = msgOut3.Text + timer + ": Auto Program finished :" + (this.success ? "[pass]\r\n" : "[fail!!!]\r\n");
            this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
            this.MsgOut.ScrollToCaret();
            this.bt_auto.Enabled = true;
        }

        // Token: 0x0600009B RID: 155 RVA: 0x0000706C File Offset: 0x0000526C
        private void mcu_verify(object para)
        {
            if (this.run)
            {
                return;
            }
            this.run = true;
            Main main = (Main)para;
            int result = 0;
            bool init = true;
            uint crc_tmp = 0U;
            this.crc_idx = 0;
            this.success = true;
            if (!this.g_sel_usb_path)
            {
                if (this.g_enable_dual_partition)
                {
                    uint i = 0U;
                    while (i <= this.program_size_p1 + 4096U + this.program_shift)
                    {
                        uint remain = this.program_size_p1 + 4096U + this.program_shift - i;
                        if (remain > 16384U)
                        {
                            if (init)
                            {
                                result = this.Mcu.flash_checksum(i, 16384U, true, ref crc_tmp);
                                init = false;
                            }
                            else
                            {
                                result = this.Mcu.flash_checksum(i, 16384U, false, ref crc_tmp);
                            }
                            i += 16384U;
                            if (result < 0)
                            {
                                break;
                            }
                            Console.WriteLine("program crc = " + this.verify_crc_tbl[this.crc_idx].ToString("x") + " verif crc = " + crc_tmp.ToString("x"));
                            Console.WriteLine(i.ToString("x"));
                            uint[] array = this.verify_crc_tbl;
                            int num = this.crc_idx;
                            this.crc_idx = num + 1;
                            if (array[num] != crc_tmp)
                            {
                                this.success = false;
                                RichTextBox msgOut = this.MsgOut;
                                msgOut.Text = msgOut.Text + "error: verify block " + i.ToString("x") + " crc fail\r\n";
                                break;
                            }
                            this.pbar.Value = (int)((i + 4096U) / this.program_size * 50f) % 101;
                        }
                        else
                        {
                            if (init)
                            {
                                result = this.Mcu.flash_checksum(i, remain, true, ref crc_tmp);
                                init = false;
                            }
                            else
                            {
                                result = this.Mcu.flash_checksum(i, remain, false, ref crc_tmp);
                            }
                            i += remain;
                            Console.WriteLine("program crc = " + this.verify_crc_tbl[this.crc_idx].ToString("x") + " verif crc = " + crc_tmp.ToString("x"));
                            Console.WriteLine(i.ToString("x"));
                            uint[] array2 = this.verify_crc_tbl;
                            int num = this.crc_idx;
                            this.crc_idx = num + 1;
                            if (array2[num] != crc_tmp)
                            {
                                this.success = false;
                                RichTextBox msgOut2 = this.MsgOut;
                                msgOut2.Text = msgOut2.Text + "error: verify block " + i.ToString("x") + " crc fail\r\n";
                                break;
                            }
                            break;
                        }
                    }
                    uint j = this.OFFSET_PAR_2_START & 268435455U;
                    while (j <= this.program_size_p2 + (this.OFFSET_PAR_2_START & 268435455U))
                    {
                        uint remain2 = this.program_size_p2 + (this.OFFSET_PAR_2_START & 268435455U) - j;
                        if (remain2 > 16384U)
                        {
                            if (init)
                            {
                                result = this.Mcu.flash_checksum(j, 16384U, true, ref crc_tmp);
                                init = false;
                            }
                            else
                            {
                                result = this.Mcu.flash_checksum(j, 16384U, false, ref crc_tmp);
                            }
                            j += 16384U;
                            if (result < 0)
                            {
                                break;
                            }
                            Console.WriteLine("program crc = " + this.verify_crc_tbl[this.crc_idx].ToString("x") + " verif crc = " + crc_tmp.ToString("x"));
                            Console.WriteLine(j.ToString("x"));
                            uint[] array3 = this.verify_crc_tbl;
                            int num = this.crc_idx;
                            this.crc_idx = num + 1;
                            if (array3[num] != crc_tmp)
                            {
                                this.success = false;
                                RichTextBox msgOut3 = this.MsgOut;
                                msgOut3.Text = msgOut3.Text + "error: verify block " + j.ToString("x") + " crc fail\r\n";
                                break;
                            }
                            this.pbar.Value = (int)((j + 4096U) / this.program_size * 50f) % 101 + 50;
                        }
                        else
                        {
                            if (init)
                            {
                                result = this.Mcu.flash_checksum(j, remain2, true, ref crc_tmp);
                            }
                            else
                            {
                                result = this.Mcu.flash_checksum(j, remain2, false, ref crc_tmp);
                            }
                            j += remain2;
                            Console.WriteLine("program crc = " + this.verify_crc_tbl[this.crc_idx].ToString("x") + " verif crc = " + crc_tmp.ToString("x"));
                            Console.WriteLine(j.ToString("x"));
                            uint[] array4 = this.verify_crc_tbl;
                            int num = this.crc_idx;
                            this.crc_idx = num + 1;
                            if (array4[num] != crc_tmp)
                            {
                                this.success = false;
                                RichTextBox msgOut4 = this.MsgOut;
                                msgOut4.Text = msgOut4.Text + "error: verify block " + j.ToString("x") + " crc fail\r\n";
                                break;
                            }
                            break;
                        }
                    }
                }
                else
                {
                    uint k = 0U;
                    while (k <= this.program_size)
                    {
                        uint remain3 = this.program_size - k;
                        if (remain3 > 16384U)
                        {
                            if (init)
                            {
                                result = this.Mcu.flash_checksum(k, 16384U, true, ref crc_tmp);
                                init = false;
                            }
                            else
                            {
                                result = this.Mcu.flash_checksum(k, 16384U, false, ref crc_tmp);
                            }
                            k += 16384U;
                            if (result < 0)
                            {
                                break;
                            }
                            Console.WriteLine("program crc = " + this.verify_crc_tbl[this.crc_idx].ToString("x") + " verif crc = " + crc_tmp.ToString("x"));
                            uint[] array5 = this.verify_crc_tbl;
                            int num = this.crc_idx;
                            this.crc_idx = num + 1;
                            if (array5[num] != crc_tmp)
                            {
                                this.success = false;
                                RichTextBox msgOut5 = this.MsgOut;
                                msgOut5.Text = msgOut5.Text + "error: verify block " + k.ToString("x") + " crc fail\r\n";
                                break;
                            }
                            this.pbar.Value = (int)((k + 4096U) / this.program_size * 100f) % 101;
                        }
                        else
                        {
                            if (init)
                            {
                                result = this.Mcu.flash_checksum(k, remain3, true, ref crc_tmp);
                            }
                            else
                            {
                                result = this.Mcu.flash_checksum(k, remain3, false, ref crc_tmp);
                            }
                            k += remain3;
                            Console.WriteLine("program crc = " + this.verify_crc_tbl[this.crc_idx].ToString("x") + " verif crc = " + crc_tmp.ToString("x"));
                            uint[] array6 = this.verify_crc_tbl;
                            int num = this.crc_idx;
                            this.crc_idx = num + 1;
                            if (array6[num] != crc_tmp)
                            {
                                this.success = false;
                                RichTextBox msgOut6 = this.MsgOut;
                                msgOut6.Text = msgOut6.Text + "error: verify block " + k.ToString("x") + " crc fail\r\n";
                                break;
                            }
                            break;
                        }
                    }
                }
            }
            if (result < 0)
            {
                this.success = false;
            }
            if (this.success)
            {
                RichTextBox msgOut7 = this.MsgOut;
                msgOut7.Text += "info: verify pass\r\n";
            }
            this.pbar.Value = 100;
            this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
            this.MsgOut.ScrollToCaret();
            this.run = false;
        }

        // Token: 0x0600009C RID: 156 RVA: 0x00007774 File Offset: 0x00005974
        private void mcu_program(object para)
        {
            if (!this.founded_flash)
            {
                RichTextBox msgOut = this.MsgOut;
                msgOut.Text += "Warnning: no found flash in config file!!!\r\n Please add flash in Option->Setup page";
                this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
                this.MsgOut.ScrollToCaret();
                this.success = false;
            }
            if (this.run || !this.founded_flash)
            {
                return;
            }
            bool tmp = this.bt_auto.Enabled;
            this.mcu_init_program_buff(para);
            this.bt_auto.Enabled = tmp;
            this.run = true;
            Main main = (Main)para;
            this.bt_program.Enabled = false;
            if (this.g_sel_usb_path)
            {
                int time = Environment.TickCount;
                this.success = false;
                uint crc = uint.MaxValue;
                uint start_point;
                uint stop_point;
                if (this.g_cdc_partition_sel == 0)
                {
                    start_point = this.OFFSET_PAR_1_START;
                    stop_point = start_point + (this.program_size_p1 / 256U + 1U) * 256U;
                }
                else
                {
                    start_point = this.OFFSET_PAR_2_START;
                    stop_point = start_point + (this.program_size_p2 / 256U + 1U) * 256U;
                }
                Console.WriteLine("start = " + start_point.ToString("X") + ", stop = " + stop_point.ToString("X"));
                uint cur_point = start_point;
                if (!this.cdc.enter_program_page(start_point, stop_point))
                {
                    RichTextBox msgOut2 = this.MsgOut;
                    msgOut2.Text += "error: fail to program flash #1\r\n";
                    this.run = false;
                    this.bt_program.Enabled = true;
                    this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
                    this.MsgOut.ScrollToCaret();
                    return;
                }
                while (cur_point < stop_point)
                {
                    byte[] page = new byte[256];
                    for (int i = 0; i < 256; i++)
                    {
                        checked
                        {
                            page[i] = this.Mcu.program_buff[(int)((IntPtr)(unchecked((ulong)(cur_point & 16777215U) + (ulong)((long)i))))];
                        }
                    }
                    if (!this.cdc.continue_program_page(page, ref crc))
                    {
                        RichTextBox msgOut3 = this.MsgOut;
                        msgOut3.Text += "error: fail to program flash #2\r\n";
                        this.run = false;
                        this.bt_program.Enabled = true;
                        this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
                        this.MsgOut.ScrollToCaret();
                        return;
                    }
                    uint ck = this.get_crc32(cur_point & 16777215U, 256U, false);
                    Console.WriteLine(ck.ToString("x") + ", rb " + crc.ToString("x"));
                    if (ck != crc)
                    {
                        RichTextBox msgOut4 = this.MsgOut;
                        msgOut4.Text += "error: fail to program flash #3\r\n";
                        this.run = false;
                        this.bt_program.Enabled = true;
                        this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
                        this.MsgOut.ScrollToCaret();
                        return;
                    }
                    cur_point += 256U;
                    this.pbar.Value = (int)((cur_point - start_point) / (stop_point - start_point) * 100f) % 99;
                }
                uint prev_serctor_start;
                uint prev_serctor_stop;
                uint flag_page_start;
                uint flag_page_stop;
                if (this.g_cdc_partition_sel == 0)
                {
                    prev_serctor_start = this.OFFSET_PAR_2_FLAG - 4095U;
                    prev_serctor_stop = this.OFFSET_PAR_2_FLAG + 1U;
                    flag_page_start = this.OFFSET_PAR_1_FLAG - 255U;
                    flag_page_stop = this.OFFSET_PAR_1_FLAG + 1U;
                }
                else
                {
                    prev_serctor_start = this.OFFSET_PAR_1_FLAG - 4095U;
                    prev_serctor_stop = this.OFFSET_PAR_1_FLAG + 1U;
                    flag_page_start = this.OFFSET_PAR_2_FLAG - 255U;
                    flag_page_stop = this.OFFSET_PAR_2_FLAG + 1U;
                }
                if (this.cdc.erase_flashblock(prev_serctor_start, prev_serctor_stop))
                {
                    RichTextBox msgOut5 = this.MsgOut;
                    msgOut5.Text = string.Concat(new string[]
                    {
                        msgOut5.Text,
                        "info: success to clear prev FLAG serctor",
                        prev_serctor_start.ToString("x"),
                        " to ",
                        prev_serctor_stop.ToString("x"),
                        "\r\n"
                    });
                }
                else
                {
                    this.success = false;
                    RichTextBox msgOut6 = this.MsgOut;
                    msgOut6.Text += "error: fail to clear prev FLAG serctor\r\n";
                }
                byte[] page2 = new byte[256];
                for (int j = 0; j < 255; j++)
                {
                    page2[j] = byte.MaxValue;
                }
                page2[255] = 170;
                if (!this.cdc.enter_program_page(flag_page_start, flag_page_stop))
                {
                    this.success = false;
                    RichTextBox msgOut7 = this.MsgOut;
                    msgOut7.Text += "error: fail to write FLAG\r\n";
                }
                else if (!this.cdc.continue_program_page(page2, ref crc))
                {
                    this.success = false;
                    RichTextBox msgOut8 = this.MsgOut;
                    msgOut8.Text += "error: fail to write FLAG\r\n";
                }
                else
                {
                    RichTextBox msgOut9 = this.MsgOut;
                    msgOut9.Text = msgOut9.Text + "info: success to write FLAG" + (flag_page_stop - 1U).ToString("x") + "\r\n";
                }
                this.pbar.Value = 100;
                this.success = true;
                RichTextBox msgOut10 = this.MsgOut;
                msgOut10.Text = msgOut10.Text + "info: success to program flash, take(" + ((float)(Environment.TickCount - time) / 1000f).ToString() + "s)\r\n";
            }
            else
            {
                this.crc_idx = 0;
                for (int k = 0; k < 128; k++)
                {
                    this.verify_crc_tbl[k] = uint.MaxValue;
                }
                int result = 0;
                this.pbar.Value = 0;
                bool init = true;
                int time2 = Environment.TickCount;
                if (this.g_enable_dual_partition)
                {
                    uint l = 0U;
                    while (l <= this.program_size_p1 + 4096U + this.program_shift)
                    {
                        uint remain = this.program_size_p1 + 4096U + this.program_shift - l;
                        int num;
                        if (remain <= 16384U)
                        {
                            if (init)
                            {
                                result = this.Mcu.flash_program(l, remain, true);
                                init = false;
                            }
                            else
                            {
                                result = this.Mcu.flash_program(l, remain, false);
                            }
                            uint[] array = this.verify_crc_tbl;
                            num = this.crc_idx;
                            this.crc_idx = num + 1;
                            array[num] = this.get_crc32(l, remain, false);
                            l += remain;
                            break;
                        }
                        if (init)
                        {
                            result = this.Mcu.flash_program(l, 16384U, true);
                            init = false;
                        }
                        else
                        {
                            result = this.Mcu.flash_program(l, 16384U, false);
                        }
                        uint[] array2 = this.verify_crc_tbl;
                        num = this.crc_idx;
                        this.crc_idx = num + 1;
                        array2[num] = this.get_crc32(l, 16384U, false);
                        l += 16384U;
                        if (result < 0)
                        {
                            break;
                        }
                        this.pbar.Value = (int)((l + 4096U) / this.program_size * 50f) % 100;
                    }
                    uint m = this.OFFSET_PAR_2_START & 268435455U;
                    while (m <= this.program_size_p2 + (this.OFFSET_PAR_2_START & 268435455U))
                    {
                        uint remain2 = this.program_size_p2 + (this.OFFSET_PAR_2_START & 268435455U) - m;
                        int num;
                        if (remain2 <= 16384U)
                        {
                            if (init)
                            {
                                result = this.Mcu.flash_program(m, remain2, true);
                            }
                            else
                            {
                                result = this.Mcu.flash_program(m, remain2, false);
                            }
                            uint[] array3 = this.verify_crc_tbl;
                            num = this.crc_idx;
                            this.crc_idx = num + 1;
                            array3[num] = this.get_crc32(m, remain2, false);
                            m += remain2;
                            break;
                        }
                        if (init)
                        {
                            result = this.Mcu.flash_program(m, 16384U, true);
                            init = false;
                        }
                        else
                        {
                            result = this.Mcu.flash_program(m, 16384U, false);
                        }
                        uint[] array4 = this.verify_crc_tbl;
                        num = this.crc_idx;
                        this.crc_idx = num + 1;
                        array4[num] = this.get_crc32(m, 16384U, false);
                        m += 16384U;
                        if (result < 0)
                        {
                            break;
                        }
                        this.pbar.Value = (int)((m + 4096U) / this.program_size * 49f) % 100 + 50;
                    }
                    result = this.Mcu.flash_program(this.offset_of_dual_flag & 4294967040U, 256U, true);
                }
                else
                {
                    uint n = 0U;
                    while (n <= this.program_size)
                    {
                        uint remain3 = this.program_size - n;
                        int num;
                        if (remain3 <= 16384U)
                        {
                            if (init)
                            {
                                result = this.Mcu.flash_program(n, remain3, true);
                            }
                            else
                            {
                                result = this.Mcu.flash_program(n, remain3, false);
                            }
                            uint[] array5 = this.verify_crc_tbl;
                            num = this.crc_idx;
                            this.crc_idx = num + 1;
                            array5[num] = this.get_crc32(n, remain3, false);
                            n += remain3;
                            break;
                        }
                        if (init)
                        {
                            result = this.Mcu.flash_program(n, 16384U, true);
                            init = false;
                        }
                        else
                        {
                            result = this.Mcu.flash_program(n, 16384U, false);
                        }
                        uint[] array6 = this.verify_crc_tbl;
                        num = this.crc_idx;
                        this.crc_idx = num + 1;
                        array6[num] = this.get_crc32(n, 16384U, false);
                        n += 16384U;
                        if (result < 0)
                        {
                            break;
                        }
                        this.pbar.Value = (int)((n + 4096U) / this.program_size * 100f) % 100;
                    }
                }
                this.pbar.Value = 100;
                if (result < 0)
                {
                    RichTextBox msgOut11 = this.MsgOut;
                    msgOut11.Text += "error: fail to program flash\r\n";
                }
                else
                {
                    RichTextBox msgOut12 = this.MsgOut;
                    msgOut12.Text = msgOut12.Text + "info: success to program flash, take(" + ((float)(Environment.TickCount - time2) / 1000f).ToString() + "s)\r\n";
                }
                this.success = true;
                if (result < 0)
                {
                    this.success = false;
                }
            }
            this.run = false;
            this.bt_program.Enabled = true;
            this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
            this.MsgOut.ScrollToCaret();
        }

        // Token: 0x0600009D RID: 157 RVA: 0x00008160 File Offset: 0x00006360
        private void mcu_init_program_buff(object para)
        {
            if (this.run)
            {
                return;
            }
            this.run = true;
            Main main = (Main)para;
            FileStream fs = new FileStream(this.load_path, FileMode.Open, FileAccess.Read);
            BinaryReader bin_read = new BinaryReader(fs);
            Console.WriteLine("bin length = " + fs.Length.ToString("X8"));
            if (fs.Length > (long)((ulong)this.flash_size))
            {
                RichTextBox msgOut = this.MsgOut;
                msgOut.Text = msgOut.Text + "Warrning: Binary size is over " + (this.flash_size / 1024U).ToString() + "KB !!!";
                this.program_size = this.flash_size;
            }
            else
            {
                this.program_size = (uint)fs.Length;
            }
            int i = 0;
            while ((long)i < (long)((ulong)this.flash_size))
            {
                this.Mcu.program_buff[i] = byte.MaxValue;
                i++;
            }
            byte[] svid_tag = new byte[]
            {
                170, 170, 170, 170, 0, 0, 0, 0, 0, 0,
                85, 85, 85, 85
            };
            i = 0;
            while ((long)i < (long)((ulong)this.program_size))
            {
                this.Mcu.program_buff[i] = bin_read.ReadByte();
                i++;
            }
            bool finded = false;
            i = 0;
            while ((long)i < (long)((ulong)this.program_size))
            {
                if (this.Mcu.program_buff[i] == svid_tag[0] && this.Mcu.program_buff[i + 1] == svid_tag[1] && this.Mcu.program_buff[i + 2] == svid_tag[2] && this.Mcu.program_buff[i + 3] == svid_tag[3] && this.Mcu.program_buff[i + 10] == svid_tag[10] && this.Mcu.program_buff[i + 11] == svid_tag[11] && this.Mcu.program_buff[i + 12] == svid_tag[12] && this.Mcu.program_buff[i + 13] == svid_tag[13])
                {
                    RichTextBox msgOut2 = this.MsgOut;
                    msgOut2.Text = string.Concat(new string[]
                    {
                        msgOut2.Text,
                        "Detected svid_tag ",
                        this.Mcu.program_buff[i + 4].ToString("X2"),
                        this.Mcu.program_buff[i + 5].ToString("X2"),
                        this.Mcu.program_buff[i + 6].ToString("X2"),
                        this.Mcu.program_buff[i + 7].ToString("X2"),
                        this.Mcu.program_buff[i + 8].ToString("X2"),
                        this.Mcu.program_buff[i + 9].ToString("X2"),
                        "\r\n"
                    });
                    finded = true;
                    break;
                }
                i++;
            }
            this.program_shift = 0U;
            if (finded && this.Mcu.program_buff[i + 4] == 34 && this.Mcu.program_buff[i + 5] == 2)
            {
                this.program_shift = 4096U;
                if (this.program_size < 524288U)
                {
                    this.program_size += this.program_shift;
                    byte[] tmp_buf = new byte[524288];
                    int j = 0;
                    i = 0;
                    while ((long)i < (long)((ulong)this.program_size))
                    {
                        if ((long)i < (long)((ulong)this.program_shift))
                        {
                            tmp_buf[i] = byte.MaxValue;
                        }
                        else
                        {
                            tmp_buf[i] = this.Mcu.program_buff[j];
                            j++;
                        }
                        i++;
                    }
                    i = 0;
                    while ((long)i < (long)((ulong)this.program_size))
                    {
                        this.Mcu.program_buff[i] = tmp_buf[i];
                        i++;
                    }
                }
            }
            uint bin_crc = this.xcrc32(this.Mcu.program_buff, (int)this.program_size);
            RichTextBox msgOut3 = this.MsgOut;
            msgOut3.Text = msgOut3.Text + "Binary crc-32: 0x" + bin_crc.ToString("x8") + "\r\n";
            if (this.g_enable_dual_partition || this.g_sel_usb_path)
            {
                switch (this.g_sel_partition_size)
                {
                case 0:
                    this.OFFSET_PAR_1_START = 536875008U;
                    this.OFFSET_PAR_1_FLAG = 537133055U;
                    this.OFFSET_PAR_2_START = 537133056U;
                    this.OFFSET_PAR_2_FLAG = 537391103U;
                    break;
                case 1:
                    this.OFFSET_PAR_1_START = 536875008U;
                    this.OFFSET_PAR_1_FLAG = 537001983U;
                    this.OFFSET_PAR_2_START = 537001984U;
                    this.OFFSET_PAR_2_FLAG = 537128959U;
                    break;
                case 2:
                    this.OFFSET_PAR_1_START = 536875008U;
                    this.OFFSET_PAR_1_FLAG = 537395199U;
                    this.OFFSET_PAR_2_START = 537395200U;
                    this.OFFSET_PAR_2_FLAG = 537915391U;
                    break;
                }
                this.OFFSET_PAR_1_START += this.program_shift;
                this.OFFSET_PAR_2_FLAG -= this.program_shift;
                if (this.Mcu.program_buff[(int)(this.OFFSET_PAR_2_FLAG & 268435455U)] == 170)
                {
                    this.offset_of_dual_flag = this.OFFSET_PAR_2_FLAG & 268435455U;
                }
                else
                {
                    this.offset_of_dual_flag = this.OFFSET_PAR_1_FLAG & 268435455U;
                }
                uint cnt_all = 0U;
                uint cnt_FF = 0U;
                for (i = (int)(4096U + this.program_shift); i < (int)((this.OFFSET_PAR_2_START & 268435455U) - 1024U); i++)
                {
                    if (this.Mcu.program_buff[i] == 255)
                    {
                        cnt_FF += 1U;
                    }
                    else
                    {
                        cnt_FF = 0U;
                    }
                    if (cnt_FF > 512U)
                    {
                        break;
                    }
                    cnt_all += 1U;
                }
                this.program_size_p1 = cnt_all;
                cnt_all = 0U;
                cnt_FF = 0U;
                for (i = (int)(this.OFFSET_PAR_2_START & 268435455U); i < (int)((this.OFFSET_PAR_2_FLAG & 268435455U) - 1023U); i++)
                {
                    if (this.Mcu.program_buff[i] == 255)
                    {
                        cnt_FF += 1U;
                    }
                    else
                    {
                        cnt_FF = 0U;
                    }
                    if (cnt_FF > 512U)
                    {
                        break;
                    }
                    cnt_all += 1U;
                }
                this.program_size_p2 = cnt_all;
                Console.WriteLine(this.program_size_p1.ToString("X") + ", " + this.program_size_p2.ToString("X"));
            }
            this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
            this.MsgOut.ScrollToCaret();
            this.bt_auto.Enabled = true;
            this.bt_program.Enabled = true;
            this.run = false;
        }

        // Token: 0x0600009E RID: 158 RVA: 0x000087D0 File Offset: 0x000069D0
        private void mcu_halt(object para)
        {
            if (this.run)
            {
                return;
            }
            this.run = true;
            this.bt_halt.Enabled = false;
            bool erase = this.bt_erase.Enabled;
            this.bt_erase.Enabled = false;
            bool program = this.bt_program.Enabled;
            this.bt_program.Enabled = false;
            Main main = (Main)para;
            this.success = true;
            if (this.g_sel_usb_path)
            {
                if (this.cdc == null || this.cdc._port == null || (this.cdc._port != null && !this.cdc._port.IsOpen))
                {
                    this.cdc = new usb_cdc();
                    if (this.cdc._port != null)
                    {
                        if (this.cdc._port.IsOpen)
                        {
                            RichTextBox msgOut = this.MsgOut;
                            msgOut.Text += "usbc_cdc connected\r\n";
                        }
                        else
                        {
                            RichTextBox msgOut2 = this.MsgOut;
                            msgOut2.Text += "usbc_cdc not connected\r\n";
                        }
                    }
                    else
                    {
                        RichTextBox msgOut3 = this.MsgOut;
                        msgOut3.Text += "usb device not connected\r\n";
                    }
                }
                if (this.cdc._port != null)
                {
                    if (this.cdc.enter_update())
                    {
                        RichTextBox msgOut4 = this.MsgOut;
                        msgOut4.Text += "cdc enter update mode\r\n";
                    }
                    else
                    {
                        RichTextBox msgOut5 = this.MsgOut;
                        msgOut5.Text += "cdc fail to enter update mode!!!\r\n";
                    }
                    if (this.cdc.rd_flashid(ref this.Mcu.FLASH_ID))
                    {
                        RichTextBox msgOut6 = this.MsgOut;
                        msgOut6.Text = msgOut6.Text + "flash ID " + this.Mcu.FLASH_ID.ToString("X") + "\r\n";
                    }
                    else
                    {
                        RichTextBox msgOut7 = this.MsgOut;
                        msgOut7.Text += "cdc fail to read flash ID!!!\r\n";
                    }
                    byte[] flag = new byte[1];
                    if (this.cdc.rd_flashdata(this.OFFSET_PAR_2_FLAG, 1, ref flag))
                    {
                        RichTextBox msgOut8 = this.MsgOut;
                        msgOut8.Text = msgOut8.Text + "read FLAG is " + flag[0].ToString("X2") + "\r\n";
                        if (flag[0] == 170)
                        {
                            this.g_cdc_partition_sel = 0;
                            RichTextBox msgOut9 = this.MsgOut;
                            msgOut9.Text += "cdc select target Partition A\r\n";
                        }
                        else
                        {
                            this.g_cdc_partition_sel = 1;
                            RichTextBox msgOut10 = this.MsgOut;
                            msgOut10.Text += "cdc select target Partition B\r\n";
                        }
                    }
                    else
                    {
                        RichTextBox msgOut11 = this.MsgOut;
                        msgOut11.Text += "cdc fail to read dual partiton FLAG!!!\r\n";
                    }
                    byte sr = 0;
                    if (this.cdc.rd_flashsr(ref sr))
                    {
                        this.Mcu.FLASH_SR = (ushort)sr;
                        RichTextBox msgOut12 = this.MsgOut;
                        msgOut12.Text = msgOut12.Text + "read flash SR is " + this.Mcu.FLASH_SR.ToString("X2") + "\r\n";
                    }
                    else
                    {
                        RichTextBox msgOut13 = this.MsgOut;
                        msgOut13.Text += "cdc fail to read flash SR!!!\r\n";
                    }
                }
            }
            else
            {
                if (this.reset_jtag() < 0)
                {
                    this.success = false;
                    RichTextBox msgOut14 = this.MsgOut;
                    msgOut14.Text += this.Mcu.info;
                    RichTextBox msgOut15 = this.MsgOut;
                    msgOut15.Text += "\r\nerror: fail to examine riscv\r\n";
                }
                else
                {
                    RichTextBox msgOut16 = this.MsgOut;
                    msgOut16.Text += this.Mcu.info;
                    RichTextBox msgOut17 = this.MsgOut;
                    msgOut17.Text = msgOut17.Text + "flash SR = " + this.Mcu.FLASH_SR.ToString("X2") + "\r\n";
                    RichTextBox msgOut18 = this.MsgOut;
                    msgOut18.Text += "\r\ninfo: success to examine riscv\r\n";
                }
                this.Mcu.info = "";
            }
            this.bt_halt.Enabled = true;
            this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
            this.MsgOut.ScrollToCaret();
            this.bt_erase.Enabled = erase;
            this.bt_program.Enabled = program;
            this.flash_setting();
            this.run = false;
        }

        // Token: 0x0600009F RID: 159 RVA: 0x00008C14 File Offset: 0x00006E14
        private void mcu_resume(object para)
        {
            if (this.run)
            {
                return;
            }
            this.run = true;
            this.bt_resume.Enabled = false;
            Main main = (Main)para;
            if (this.g_sel_usb_path)
            {
                if (this.cdc.exit_update())
                {
                    RichTextBox msgOut = this.MsgOut;
                    msgOut.Text += "cdc exit update mode\r\n";
                }
                else
                {
                    RichTextBox msgOut2 = this.MsgOut;
                    msgOut2.Text += "cdc fail to exit update mode!!!\r\n";
                }
            }
            else
            {
                this.Mcu.info = "";
                if (this.Mcu.riscv_resume(true) < 0)
                {
                    RichTextBox msgOut3 = this.MsgOut;
                    msgOut3.Text += this.Mcu.info;
                    RichTextBox msgOut4 = this.MsgOut;
                    msgOut4.Text += "error: fail to reset riscv\r\n";
                }
                else
                {
                    RichTextBox msgOut5 = this.MsgOut;
                    msgOut5.Text += this.Mcu.info;
                    RichTextBox msgOut6 = this.MsgOut;
                    msgOut6.Text += "info: success to reset riscv\r\n";
                }
                this.Mcu.info = "";
            }
            this.bt_resume.Enabled = true;
            this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
            this.MsgOut.ScrollToCaret();
            this.run = false;
        }

        // Token: 0x060000A0 RID: 160 RVA: 0x00008D7C File Offset: 0x00006F7C
        private void mcu_erase(object para)
        {
            if (this.run)
            {
                return;
            }
            this.run = true;
            this.bt_erase.Enabled = false;
            Main main = (Main)para;
            if ((this.Mcu.FLASH_SR & 252) != 0)
            {
                if (this.g_sel_usb_path)
                {
                    if (this.cdc.wr_flashsr(0))
                    {
                        RichTextBox msgOut = this.MsgOut;
                        msgOut.Text += "info: success to clear SR\r\n";
                    }
                    else
                    {
                        RichTextBox msgOut2 = this.MsgOut;
                        msgOut2.Text += "error: fail to clear SR\r\n";
                    }
                }
                else
                {
                    int result = this.Mcu.flash_sr_protect(false);
                    if (result < 0)
                    {
                        RichTextBox msgOut3 = this.MsgOut;
                        msgOut3.Text += "error: fail to clear SR\r\n";
                    }
                    else
                    {
                        RichTextBox msgOut4 = this.MsgOut;
                        msgOut4.Text += "info: success to clear SR\r\n";
                    }
                }
            }
            this.success = true;
            if (this.g_sel_usb_path)
            {
                uint start;
                uint stop;
                if (this.g_cdc_partition_sel == 0)
                {
                    start = this.OFFSET_PAR_1_START;
                    stop = this.OFFSET_PAR_1_FLAG + 1U;
                }
                else
                {
                    start = this.OFFSET_PAR_2_START;
                    stop = this.OFFSET_PAR_2_FLAG + 1U;
                }
                Console.WriteLine("ready to erase " + start.ToString("x") + " to " + stop.ToString("x"));
                if (this.cdc.erase_flashblock(start, stop))
                {
                    RichTextBox msgOut5 = this.MsgOut;
                    msgOut5.Text = string.Concat(new string[]
                    {
                        msgOut5.Text,
                        "info: success to erase",
                        start.ToString("x"),
                        " to ",
                        stop.ToString("x"),
                        "\r\n"
                    });
                }
                else
                {
                    this.success = false;
                    RichTextBox msgOut6 = this.MsgOut;
                    msgOut6.Text += "error: fail to erase\r\n";
                }
            }
            else
            {
                int result;
                if (this.g_chip_erase)
                {
                    result = this.Mcu.flash_erase(0, 0, true);
                }
                else
                {
                    result = this.Mcu.flash_erase(0, 7, false);
                }
                if (result < 0)
                {
                    this.success = false;
                    RichTextBox msgOut7 = this.MsgOut;
                    msgOut7.Text += "error: fail to erase\r\n";
                }
                else
                {
                    RichTextBox msgOut8 = this.MsgOut;
                    msgOut8.Text += "info: success to erase\r\n";
                }
            }
            this.bt_erase.Enabled = true;
            this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
            this.MsgOut.ScrollToCaret();
            this.run = false;
        }

        // Token: 0x060000A1 RID: 161 RVA: 0x00008FF8 File Offset: 0x000071F8
        private void mcu_read(object para)
        {
            if (this.run)
            {
                return;
            }
            this.mcu_halt(para);
            if (!this.success)
            {
                return;
            }
            this.run = true;
            this.bt_read.Enabled = false;
            Main main = (Main)para;
            this.pbar.Value = 0;
            if (!this.g_sel_usb_path)
            {
                RichTextBox msgOut = this.MsgOut;
                msgOut.Text += "info: reading..\r\n";
                for (uint i = 0U; i < this.flash_size; i += 4096U)
                {
                    if (this.Mcu.flash_read(i, 4096U) < 0)
                    {
                        RichTextBox msgOut2 = this.MsgOut;
                        msgOut2.Text += "error: fail to read\r\n";
                        break;
                    }
                    this.pbar.Value = (int)((i + 4096U) / this.flash_size * 100f) % 101;
                    Console.WriteLine(this.pbar.Value.ToString());
                }
                this.pbar.Value = 100;
                RichTextBox msgOut3 = this.MsgOut;
                msgOut3.Text += "info: success to read\r\n";
            }
            this.bt_read.Enabled = true;
            this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
            this.MsgOut.ScrollToCaret();
            this.readed = true;
            this.run = false;
        }

        // Token: 0x060000A2 RID: 162 RVA: 0x0000915A File Offset: 0x0000735A
        private void sel_252KB(object sender, EventArgs e)
        {
            if (this.g_sel_partition_size == 0)
            {
                return;
            }
            this.g_sel_partition_size = 0;
            this.partitionSize252KBToolStripMenuItem.Image = Resources.onoff;
            this.partitionSize124KBToolStripMenuItem.Image = null;
            this.partitionSize508KBToolStripMenuItem.Image = null;
            this.save_config();
        }

        // Token: 0x060000A3 RID: 163 RVA: 0x0000919C File Offset: 0x0000739C
        private void sel_124KB(object sender, EventArgs e)
        {
            if (this.g_sel_partition_size == 1)
            {
                return;
            }
            this.g_sel_partition_size = 1;
            this.partitionSize252KBToolStripMenuItem.Image = null;
            this.partitionSize124KBToolStripMenuItem.Image = Resources.onoff;
            this.partitionSize508KBToolStripMenuItem.Image = null;
            this.save_config();
        }

        // Token: 0x060000A4 RID: 164 RVA: 0x000091E8 File Offset: 0x000073E8
        private void sel_508KB(object sender, EventArgs e)
        {
            if (this.g_sel_partition_size == 2)
            {
                return;
            }
            this.g_sel_partition_size = 2;
            this.partitionSize252KBToolStripMenuItem.Image = null;
            this.partitionSize124KBToolStripMenuItem.Image = null;
            this.partitionSize508KBToolStripMenuItem.Image = Resources.onoff;
            this.save_config();
        }

        // Token: 0x060000A5 RID: 165 RVA: 0x00009234 File Offset: 0x00007434
        private void bt_gen_dual_partition_bin(object sender, EventArgs e)
        {
            byte[] default_tbl = new byte[]
            {
                55, 245, 7, 32, 19, 5, 245, byte.MaxValue, 131, 66,
                5, 0, 19, 3, 160, 10, 99, 152, 98, 0,
                183, 3, 4, 32, 147, 131, 3, 0, 103, 128,
                3, 0, 183, 19, 0, 32, 147, 131, 3, 0,
                103, 128, 3, 0, 0, 0, 0, 0
            };
            byte[] svid_tag = new byte[]
            {
                170, 170, 170, 170, 0, 0, 0, 0, 0, 0,
                85, 85, 85, 85
            };
            bool finded = false;
            int i = 0;
            while ((long)i < (long)((ulong)this.program_size_p1))
            {
                if (this.partition_1_buf[i] == svid_tag[0] && this.partition_1_buf[i + 1] == svid_tag[1] && this.partition_1_buf[i + 2] == svid_tag[2] && this.partition_1_buf[i + 3] == svid_tag[3] && this.partition_1_buf[i + 10] == svid_tag[10] && this.partition_1_buf[i + 11] == svid_tag[11] && this.partition_1_buf[i + 12] == svid_tag[12] && this.partition_1_buf[i + 13] == svid_tag[13])
                {
                    RichTextBox msgOut = this.MsgOut;
                    msgOut.Text = string.Concat(new string[]
                    {
                        msgOut.Text,
                        "Detected svid_tag ",
                        this.partition_1_buf[i + 4].ToString("X2"),
                        this.partition_1_buf[i + 5].ToString("X2"),
                        this.partition_1_buf[i + 6].ToString("X2"),
                        this.partition_1_buf[i + 7].ToString("X2"),
                        this.partition_1_buf[i + 8].ToString("X2"),
                        this.partition_1_buf[i + 9].ToString("X2"),
                        "\r\n"
                    });
                    finded = true;
                    break;
                }
                i++;
            }
            this.program_shift = 0U;
            if (finded && this.partition_1_buf[i + 4] == 34 && this.partition_1_buf[i + 5] == 2)
            {
                this.program_shift = 4096U;
            }
            uint dual_flash_size = 0U;
            switch (this.g_sel_partition_size)
            {
            case 0:
                this.OFFSET_PAR_1_START = 536875008U;
                this.OFFSET_PAR_1_FLAG = 537133055U;
                this.OFFSET_PAR_2_START = 537133056U;
                this.OFFSET_PAR_2_FLAG = 537391103U;
                dual_flash_size = 524288U;
                break;
            case 1:
                this.OFFSET_PAR_1_START = 536875008U;
                this.OFFSET_PAR_1_FLAG = 537001983U;
                this.OFFSET_PAR_2_START = 537001984U;
                this.OFFSET_PAR_2_FLAG = 537128959U;
                dual_flash_size = 262144U;
                break;
            case 2:
                this.OFFSET_PAR_1_START = 536875008U;
                this.OFFSET_PAR_1_FLAG = 537395199U;
                this.OFFSET_PAR_2_START = 537395200U;
                this.OFFSET_PAR_2_FLAG = 537915391U;
                dual_flash_size = 1048576U;
                break;
            }
            this.OFFSET_PAR_1_START += this.program_shift;
            this.OFFSET_PAR_2_FLAG -= this.program_shift;
            uint tmp = this.OFFSET_PAR_2_FLAG + 1U;
            default_tbl[3] = (byte)(tmp >> 24);
            default_tbl[2] = (byte)(tmp >> 16);
            byte[] array = default_tbl;
            int num = 1;
            array[num] &= 15;
            byte[] array2 = default_tbl;
            int num2 = 1;
            array2[num2] |= (byte)((tmp >> 8) & 240U);
            tmp = this.OFFSET_PAR_2_START;
            uint tmp2;
            if ((tmp & 4095U) != 0U)
            {
                tmp2 = 4096U - (tmp & 4095U);
                tmp += 4096U;
            }
            else
            {
                tmp2 = 0U;
            }
            default_tbl[23] = (byte)(tmp >> 24);
            default_tbl[22] = (byte)(tmp >> 16);
            byte[] array3 = default_tbl;
            int num3 = 21;
            array3[num3] &= 15;
            byte[] array4 = default_tbl;
            int num4 = 21;
            array4[num4] |= (byte)((tmp >> 8) & 240U);
            byte[] array5 = default_tbl;
            int num5 = 26;
            array5[num5] &= 15;
            byte[] array6 = default_tbl;
            int num6 = 26;
            array6[num6] |= (byte)((tmp2 << 4) & 240U);
            default_tbl[27] = (byte)(tmp2 >> 4);
            tmp = this.OFFSET_PAR_1_START;
            default_tbl[35] = (byte)(tmp >> 24);
            default_tbl[34] = (byte)(tmp >> 16);
            byte[] array7 = default_tbl;
            int num7 = 33;
            array7[num7] &= 15;
            byte[] array8 = default_tbl;
            int num8 = 33;
            array8[num8] |= (byte)((tmp >> 8) & 240U);
            byte[] boot_tbl = new byte[4096];
            for (i = 0; i < 4096; i++)
            {
                if (i < 48)
                {
                    boot_tbl[i] = default_tbl[i];
                }
                else
                {
                    boot_tbl[i] = 0;
                }
            }
            this.dual_partition_buf = new byte[dual_flash_size];
            int offset = (int)(this.OFFSET_PAR_2_START & 268435455U);
            i = 0;
            while ((long)i < (long)((ulong)dual_flash_size))
            {
                if ((long)i < (long)((ulong)this.program_shift))
                {
                    this.dual_partition_buf[i] = byte.MaxValue;
                }
                else if ((long)i < (long)((ulong)(4096U + this.program_shift)))
                {
                    checked
                    {
                        this.dual_partition_buf[i] = boot_tbl[(int)((IntPtr)(unchecked((long)i - (long)((ulong)this.program_shift))))];
                    }
                }
                else if ((long)i < (long)((ulong)(this.program_size_p1 + (4096U + this.program_shift))))
                {
                    checked
                    {
                        this.dual_partition_buf[i] = this.partition_1_buf[(int)((IntPtr)(unchecked((long)i - (long)((ulong)(4096U + this.program_shift)))))];
                    }
                }
                else if (i >= offset && (long)i < (long)offset + (long)((ulong)this.program_size_p2))
                {
                    this.dual_partition_buf[i] = this.partition_2_buf[i - offset];
                }
                else
                {
                    this.dual_partition_buf[i] = byte.MaxValue;
                }
                i++;
            }
            if (this.g_boot_from_p1)
            {
                this.dual_partition_buf[(int)(this.OFFSET_PAR_1_FLAG & 268435455U)] = 170;
                this.dual_partition_buf[(int)(this.OFFSET_PAR_2_FLAG & 268435455U)] = byte.MaxValue;
            }
            else
            {
                this.dual_partition_buf[(int)(this.OFFSET_PAR_1_FLAG & 268435455U)] = byte.MaxValue;
                this.dual_partition_buf[(int)(this.OFFSET_PAR_2_FLAG & 268435455U)] = 170;
            }
            SaveFileDialog sv = new SaveFileDialog();
            sv.Filter = "dual partition(*.bin)|*.bin";
            if (sv.ShowDialog() == DialogResult.OK)
            {
                string FileName = sv.FileName;
                RichTextBox msgOut2 = this.MsgOut;
                msgOut2.Text = msgOut2.Text + "save dual partition bin file " + FileName + "\r\n";
                BinaryWriter binaryWriter = new BinaryWriter(new FileStream(FileName, FileMode.OpenOrCreate, FileAccess.Write));
                binaryWriter.Write(this.dual_partition_buf);
                binaryWriter.Close();
                this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
                this.MsgOut.ScrollToCaret();
            }
        }

        // Token: 0x060000A6 RID: 166 RVA: 0x00009838 File Offset: 0x00007A38
        private void mcu_init_dual_program_buff(object para, int num)
        {
            if (this.run)
            {
                return;
            }
            this.run = true;
            Main main = (Main)para;
            FileStream fs = new FileStream((num == 1) ? this.load_p1_path : this.load_p2_path, FileMode.Open, FileAccess.Read);
            BinaryReader bin_read = new BinaryReader(fs);
            Console.WriteLine("bin length = " + fs.Length.ToString("X8"));
            if (fs.Length > (long)((ulong)((this.flash_size - 8192U) / 2U)))
            {
                RichTextBox msgOut = this.MsgOut;
                msgOut.Text = msgOut.Text + "Warrning: Binary size is over " + ((this.flash_size - 8192U) / 2U).ToString() + "KB !!!";
                if (num == 1)
                {
                    this.program_size_p1 = (this.flash_size - 8192U) / 2U;
                }
                else
                {
                    this.program_size_p2 = (this.flash_size - 8192U) / 2U;
                }
            }
            else if (num == 1)
            {
                this.program_size_p1 = (uint)fs.Length;
            }
            else
            {
                this.program_size_p2 = (uint)fs.Length;
            }
            uint bin_crc;
            if (num == 1)
            {
                this.partition_1_buf = new byte[this.program_size_p1];
                int i = 0;
                while ((long)i < (long)((ulong)this.program_size_p1))
                {
                    this.partition_1_buf[i] = bin_read.ReadByte();
                    i++;
                }
                bin_crc = this.xcrc32(this.partition_1_buf, (int)this.program_size_p1);
            }
            else
            {
                this.partition_2_buf = new byte[this.program_size_p2];
                int j = 0;
                while ((long)j < (long)((ulong)this.program_size_p2))
                {
                    this.partition_2_buf[j] = bin_read.ReadByte();
                    j++;
                }
                bin_crc = this.xcrc32(this.partition_2_buf, (int)this.program_size_p2);
            }
            RichTextBox msgOut2 = this.MsgOut;
            msgOut2.Text = msgOut2.Text + "Binary crc-32: 0x" + bin_crc.ToString("x8") + "\r\n";
            this.MsgOut.SelectionStart = this.MsgOut.Text.Length;
            this.MsgOut.ScrollToCaret();
            this.run = false;
        }

        // Token: 0x060000A7 RID: 167 RVA: 0x00009A30 File Offset: 0x00007C30
        private void mcu_init_dual_program_buff_p1(object para)
        {
            this.mcu_init_dual_program_buff(para, 1);
        }

        // Token: 0x060000A8 RID: 168 RVA: 0x00009A3A File Offset: 0x00007C3A
        private void mcu_init_dual_program_buff_p2(object para)
        {
            this.mcu_init_dual_program_buff(para, 2);
        }

        // Token: 0x060000A9 RID: 169 RVA: 0x00009A44 File Offset: 0x00007C44
        private void bt_load_p1_click(object sender, EventArgs e)
        {
            OpenFileDialog op = new OpenFileDialog();
            op.Filter = "(*.bin)|*.bin";
            if (op.ShowDialog() == DialogResult.OK)
            {
                string FilePath = op.FileName.ToString();
                string fileName = op.FileName;
                this.load_p1_path = FilePath;
                if (this.load_p1_path.Contains("a.bin"))
                {
                    this.load_p2_path = this.load_p1_path.Replace("a.bin", "b.bin");
                }
                else
                {
                    if (!this.load_p1_path.Contains("1.bin"))
                    {
                        MessageBox.Show("Error: Please make binary name like \"****a.bin\" or \"****1.bin\"");
                        return;
                    }
                    this.load_p2_path = this.load_p1_path.Replace("1.bin", "2.bin");
                }
                RichTextBox msgOut = this.MsgOut;
                msgOut.Text = msgOut.Text + "load Partition 1 bin file " + this.load_p1_path + "\r\n";
                RichTextBox msgOut2 = this.MsgOut;
                msgOut2.Text = msgOut2.Text + "load Partition 2 bin file " + this.load_p2_path + "\r\n";
                this.readed = false;
                this.mcu_init_dual_program_buff_p1(this);
                this.mcu_init_dual_program_buff_p2(this);
            }
        }

        // Token: 0x060000AA RID: 170 RVA: 0x00009B54 File Offset: 0x00007D54
        private void bt_load_p2_click(object sender, EventArgs e)
        {
            OpenFileDialog op = new OpenFileDialog();
            op.Filter = "(*.bin)|*.bin";
            if (op.ShowDialog() == DialogResult.OK)
            {
                string FilePath = op.FileName.ToString();
                string fileName = op.FileName;
                this.load_p2_path = FilePath;
                if (this.load_p2_path.Contains("b.bin"))
                {
                    this.load_p1_path = this.load_p2_path.Replace("b.bin", "a.bin");
                }
                else
                {
                    if (!this.load_p2_path.Contains("2.bin"))
                    {
                        MessageBox.Show("Error: Please make binary name like \"****b.bin\" or \"****2.bin\"");
                        return;
                    }
                    this.load_p1_path = this.load_p2_path.Replace("2.bin", "1.bin");
                }
                RichTextBox msgOut = this.MsgOut;
                msgOut.Text = msgOut.Text + "load Partition 1 bin file " + this.load_p1_path + "\r\n";
                RichTextBox msgOut2 = this.MsgOut;
                msgOut2.Text = msgOut2.Text + "load Partition 2 bin file " + this.load_p2_path + "\r\n";
                this.readed = false;
                this.mcu_init_dual_program_buff_p1(this);
                this.mcu_init_dual_program_buff_p2(this);
            }
        }

        // Token: 0x060000AB RID: 171 RVA: 0x00009C63 File Offset: 0x00007E63
        private void bootFromPar1ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (!this.g_boot_from_p1)
            {
                this.g_boot_from_p1 = true;
                this.bootFromPar1ToolStripMenuItem.Image = Resources.onoff;
                this.bootFromPar2ToolStripMenuItem.Image = null;
                this.save_config();
            }
        }

        // Token: 0x060000AC RID: 172 RVA: 0x00009C96 File Offset: 0x00007E96
        private void bootFromPar2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (this.g_boot_from_p1)
            {
                this.g_boot_from_p1 = false;
                this.bootFromPar1ToolStripMenuItem.Image = null;
                this.bootFromPar2ToolStripMenuItem.Image = Resources.onoff;
                this.save_config();
            }
        }

        // Token: 0x060000AD RID: 173 RVA: 0x00009CCC File Offset: 0x00007ECC
        private void Main_KeyUp(object sender, KeyEventArgs e)
        {
            Console.WriteLine(e.KeyCode.ToString());
            if (e.KeyCode == Keys.A)
            {
                this.bt_auto_Click(sender, e);
                return;
            }
            if (e.KeyCode == Keys.H)
            {
                this.bt_halt_Click(sender, e);
            }
        }

        // Token: 0x060000AE RID: 174 RVA: 0x00009D18 File Offset: 0x00007F18
        private void MsgOut_KeyUp(object sender, KeyEventArgs e)
        {
            Console.WriteLine(e.KeyCode.ToString());
            if (e.KeyCode == Keys.A && this.bt_auto.Enabled)
            {
                this.bt_auto_Click(sender, e);
                return;
            }
            if (e.KeyCode == Keys.H && this.bt_halt.Enabled)
            {
                this.bt_halt_Click(sender, e);
            }
        }

        // Token: 0x060000AF RID: 175 RVA: 0x00009D7D File Offset: 0x00007F7D
        private void Main_Load(object sender, EventArgs e)
        {
        }

        // Token: 0x060000B0 RID: 176 RVA: 0x00009D80 File Offset: 0x00007F80
        private void jTAG10KToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (this.g_jtag_slow)
            {
                this.g_jtag_slow = false;
                this.jTAG10KToolStripMenuItem.Image = null;
            }
            else
            {
                this.g_jtag_slow = true;
                this.jTAG10KToolStripMenuItem.Image = Resources.onoff;
            }
            if (this.Mcu != null)
            {
                if (this.Mcu.gsv_bus != null && this.Mcu.gsv_bus.myFtdiDevice.IsOpen)
                {
                    this.Mcu.gsv_bus.myFtdiDevice.Close();
                }
                this.Mcu = null;
            }
            this.Mcu = new riscv(this.g_jtag_slow ? 100000U : 0U);
        }

        // Token: 0x060000B1 RID: 177 RVA: 0x00009E25 File Offset: 0x00008025
        private void extentionToolStripMenuItem_Click(object sender, EventArgs e)
        {
        }

        // Token: 0x060000B2 RID: 178 RVA: 0x00009E27 File Offset: 0x00008027
        private void toolStripMenuItem1_Click(object sender, EventArgs e)
        {
        }

        // Token: 0x060000B3 RID: 179 RVA: 0x00009E29 File Offset: 0x00008029
        private void ImageUpgradeItem_Click(object sender, EventArgs e)
        {
            new ImageUpgrade_Control
            {
                Owner = this
            }.Show();
        }

        // Token: 0x060000B4 RID: 180 RVA: 0x00009E3C File Offset: 0x0000803C
        private void enableChipEraseToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (this.g_chip_erase)
            {
                this.g_chip_erase = false;
                this.enableChipEraseToolStripMenuItem.Image = null;
                return;
            }
            this.g_chip_erase = true;
            this.enableChipEraseToolStripMenuItem.Image = Resources.onoff;
        }

        // Token: 0x060000B5 RID: 181 RVA: 0x00009E74 File Offset: 0x00008074
        public void flash_setting()
        {
            flash sel = new flash();
            new FileStream("./flash_config.json", FileMode.OpenOrCreate, FileAccess.Read).Close();
            flash[] flash_tbl = JsonConvert.DeserializeObject<flash[]>(File.ReadAllText("./flash_config.json"));
            bool get = false;
            if (flash_tbl != null)
            {
                int num = flash_tbl.Length;
                int idx = 0;
                while (num > 0)
                {
                    if (flash_tbl[idx].flash_id == this.Mcu.FLASH_ID)
                    {
                        sel = flash_tbl[idx];
                        get = true;
                        break;
                    }
                    num--;
                    idx++;
                }
            }
            this.founded_flash = true;
            if (get)
            {
                this.Mcu.flash_config(sel);
                this.Mcu.flash_cfg = sel;
                if (this.g_sel_usb_path)
                {
                    this.cmds = sel;
                }
                this.flash_size = sel.flash_size;
                this.flash_name = sel.flash_name;
                RichTextBox msgOut = this.MsgOut;
                msgOut.Text = string.Concat(new string[]
                {
                    msgOut.Text,
                    "\r\nFLASH ID = ",
                    this.Mcu.FLASH_ID.ToString("X"),
                    " (",
                    this.flash_name,
                    ")\r\n"
                });
                Console.WriteLine("==> founded");
                return;
            }
            if (this.Mcu.FLASH_ID != 1261768U && this.Mcu.FLASH_ID != 1269893U && this.Mcu.FLASH_ID != 1258078U && this.Mcu.FLASH_ID != 1269854U && this.Mcu.FLASH_ID != 1261600U && this.Mcu.FLASH_ID != 1269939U && !this.g_force_def_flash)
            {
                this.founded_flash = false;
                RichTextBox msgOut2 = this.MsgOut;
                msgOut2.Text += "Warnning: no found flash in config file!!!\r\n Please add flash in Option->Setup page";
                RichTextBox msgOut3 = this.MsgOut;
                msgOut3.Text = msgOut3.Text + "\r\nFLASH ID = " + this.Mcu.FLASH_ID.ToString("X");
                return;
            }
            sel.flash_page_size = 256U;
            sel.flash_size = 524288U;
            sel.flash_name = "default Flash";
            sel.flash_sr_bytes = 1U;
            sel.cmd_chip_erase = 199;
            sel.cmd_page_program = 2;
            sel.cmd_rd_sr = 5;
            sel.cmd_sector_erase = 32;
            sel.cmd_wr_dis = 4;
            sel.cmd_wr_en = 6;
            sel.cmd_wr_sr = 1;
            sel.cmd_wr_sr_en = 80;
            RichTextBox msgOut4 = this.MsgOut;
            msgOut4.Text = msgOut4.Text + "\r\nFLASH ID = " + this.Mcu.FLASH_ID.ToString("X") + " (use default setting)\r\n";
            this.Mcu.flash_config(sel);
            this.Mcu.flash_cfg = sel;
        }

        // Token: 0x060000B6 RID: 182 RVA: 0x0000A11C File Offset: 0x0000831C
        public uint get_crc32(uint offset, uint len, bool flash)
        {
            byte[] buf = new byte[len];
            int i = 0;
            while ((long)i < (long)((ulong)len))
            {
                checked
                {
                    if (flash)
                    {
                        buf[i] = this.Mcu.flash_hex[(int)((IntPtr)(unchecked((ulong)offset + (ulong)((long)i))))];
                    }
                    else
                    {
                        buf[i] = this.Mcu.program_buff[(int)((IntPtr)(unchecked((ulong)offset + (ulong)((long)i))))];
                    }
                }
                i++;
            }
            return this.xcrc32(buf, (int)len);
        }

        // Token: 0x060000B7 RID: 183 RVA: 0x0000A178 File Offset: 0x00008378
        public uint xcrc32(byte[] buf, int len)
        {
            uint[] crc32_table = new uint[]
            {
                0U, 79764919U, 159529838U, 222504665U, 319059676U, 398814059U, 445009330U, 507990021U, 638119352U, 583659535U,
                797628118U, 726387553U, 890018660U, 835552979U, 1015980042U, 944750013U, 1276238704U, 1221641927U, 1167319070U, 1095957929U,
                1595256236U, 1540665371U, 1452775106U, 1381403509U, 1780037320U, 1859660671U, 1671105958U, 1733955601U, 2031960084U, 2111593891U,
                1889500026U, 1952343757U, 2552477408U, 2632100695U, 2443283854U, 2506133561U, 2334638140U, 2414271883U, 2191915858U, 2254759653U,
                3190512472U, 3135915759U, 3081330742U, 3009969537U, 2905550212U, 2850959411U, 2762807018U, 2691435357U, 3560074640U, 3505614887U,
                3719321342U, 3648080713U, 3342211916U, 3287746299U, 3467911202U, 3396681109U, 4063920168U, 4143685023U, 4223187782U, 4286162673U,
                3779000052U, 3858754371U, 3904687514U, 3967668269U, 881225847U, 809987520U, 1023691545U, 969234094U, 662832811U, 591600412U,
                771767749U, 717299826U, 311336399U, 374308984U, 453813921U, 533576470U, 25881363U, 88864420U, 134795389U, 214552010U,
                2023205639U, 2086057648U, 1897238633U, 1976864222U, 1804852699U, 1867694188U, 1645340341U, 1724971778U, 1587496639U, 1516133128U,
                1461550545U, 1406951526U, 1302016099U, 1230646740U, 1142491917U, 1087903418U, 2896545431U, 2825181984U, 2770861561U, 2716262478U,
                3215044683U, 3143675388U, 3055782693U, 3001194130U, 2326604591U, 2389456536U, 2200899649U, 2280525302U, 2578013683U, 2640855108U,
                2418763421U, 2498394922U, 3769900519U, 3832873040U, 3912640137U, 3992402750U, 4088425275U, 4151408268U, 4197601365U, 4277358050U,
                3334271071U, 3263032808U, 3476998961U, 3422541446U, 3585640067U, 3514407732U, 3694837229U, 3640369242U, 1762451694U, 1842216281U,
                1619975040U, 1682949687U, 2047383090U, 2127137669U, 1938468188U, 2001449195U, 1325665622U, 1271206113U, 1183200824U, 1111960463U,
                1543535498U, 1489069629U, 1434599652U, 1363369299U, 622672798U, 568075817U, 748617968U, 677256519U, 907627842U, 853037301U,
                1067152940U, 995781531U, 51762726U, 131386257U, 177728840U, 240578815U, 269590778U, 349224269U, 429104020U, 491947555U,
                4046411278U, 4126034873U, 4172115296U, 4234965207U, 3794477266U, 3874110821U, 3953728444U, 4016571915U, 3609705398U, 3555108353U,
                3735388376U, 3664026991U, 3290680682U, 3236090077U, 3449943556U, 3378572211U, 3174993278U, 3120533705U, 3032266256U, 2961025959U,
                2923101090U, 2868635157U, 2813903052U, 2742672763U, 2604032198U, 2683796849U, 2461293480U, 2524268063U, 2284983834U, 2364738477U,
                2175806836U, 2238787779U, 1569362073U, 1498123566U, 1409854455U, 1355396672U, 1317987909U, 1246755826U, 1192025387U, 1137557660U,
                2072149281U, 2135122070U, 1912620623U, 1992383480U, 1753615357U, 1816598090U, 1627664531U, 1707420964U, 295390185U, 358241886U,
                404320391U, 483945776U, 43990325U, 106832002U, 186451547U, 266083308U, 932423249U, 861060070U, 1041341759U, 986742920U,
                613929101U, 542559546U, 756411363U, 701822548U, 3316196985U, 3244833742U, 3425377559U, 3370778784U, 3601682597U, 3530312978U,
                3744426955U, 3689838204U, 3819031489U, 3881883254U, 3928223919U, 4007849240U, 4037393693U, 4100235434U, 4180117107U, 4259748804U,
                2310601993U, 2373574846U, 2151335527U, 2231098320U, 2596047829U, 2659030626U, 2470359227U, 2550115596U, 2947551409U, 2876312838U,
                2788305887U, 2733848168U, 3165939309U, 3094707162U, 3040238851U, 2985771188U
            };
            uint crc = uint.MaxValue;
            int idx = 0;
            while (len-- > 0)
            {
                crc = (crc << 8) ^ crc32_table[(int)(((crc >> 24) ^ (uint)buf[idx]) & 255U)];
                idx++;
            }
            return crc;
        }

        // Token: 0x040000DB RID: 219
        private const string Version = "v1.00";

        // Token: 0x040000DC RID: 220
        public bool g_sel_usb_path;

        // Token: 0x040000DD RID: 221
        public bool g_force_def_flash;

        // Token: 0x040000DE RID: 222
        public int g_cdc_partition_sel;

        // Token: 0x040000DF RID: 223
        public bool g_enable_sr_protect = true;

        // Token: 0x040000E0 RID: 224
        public bool g_enable_fe2p;

        // Token: 0x040000E1 RID: 225
        public bool g_enable_dual_partition;

        // Token: 0x040000E2 RID: 226
        public int g_sel_partition_size;

        // Token: 0x040000E3 RID: 227
        public bool g_boot_from_p1 = true;

        // Token: 0x040000E4 RID: 228
        public bool g_jtag_slow;

        // Token: 0x040000E5 RID: 229
        public bool g_chip_erase;

        // Token: 0x040000E6 RID: 230
        public riscv Mcu;

        // Token: 0x040000E7 RID: 231
        private bool run;

        // Token: 0x040000E8 RID: 232
        private bool readed;

        // Token: 0x040000E9 RID: 233
        private bool founded_flash = true;

        // Token: 0x040000EA RID: 234
        private string load_path;

        // Token: 0x040000EB RID: 235
        private string load_p1_path;

        // Token: 0x040000EC RID: 236
        private string load_p2_path;

        // Token: 0x040000ED RID: 237
        public uint[] verify_crc_tbl = new uint[128];

        // Token: 0x040000EE RID: 238
        public int crc_idx;

        // Token: 0x040000EF RID: 239
        private uint program_size;

        // Token: 0x040000F0 RID: 240
        private uint program_shift;

        // Token: 0x040000F1 RID: 241
        private uint program_size_p1;

        // Token: 0x040000F2 RID: 242
        private uint program_size_p2;

        // Token: 0x040000F3 RID: 243
        private uint offset_of_dual_flag;

        // Token: 0x040000F4 RID: 244
        private const uint BLOCK_SIZE = 16384U;

        // Token: 0x040000F5 RID: 245
        public static Main Main_Form;

        // Token: 0x040000F6 RID: 246
        private bool success;

        // Token: 0x040000F7 RID: 247
        private uint flash_size = 524288U;

        // Token: 0x040000F8 RID: 248
        private string flash_name = "gd25q40";

        // Token: 0x040000F9 RID: 249
        private byte[] dual_partition_buf;

        // Token: 0x040000FA RID: 250
        private byte[] partition_1_buf;

        // Token: 0x040000FB RID: 251
        private byte[] partition_2_buf;

        // Token: 0x040000FC RID: 252
        private uint OFFSET_PAR_1_START = 536875008U;

        // Token: 0x040000FD RID: 253
        private uint OFFSET_PAR_1_FLAG = 537133055U;

        // Token: 0x040000FE RID: 254
        private uint OFFSET_PAR_2_START = 537133056U;

        // Token: 0x040000FF RID: 255
        private uint OFFSET_PAR_2_FLAG = 537391103U;

        // Token: 0x04000100 RID: 256
        private flash cmds;

        // Token: 0x04000101 RID: 257
        private usb_cdc cdc;
    }
}
