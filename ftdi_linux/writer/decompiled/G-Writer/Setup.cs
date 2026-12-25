using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Newtonsoft.Json;

namespace G_Writer
{
    // Token: 0x0200000B RID: 11
    public partial class Setup : Form
    {
        // Token: 0x0600013D RID: 317 RVA: 0x0000F808 File Offset: 0x0000DA08
        public Setup()
        {
            this.InitializeComponent();
            this.dg.Rows.Add();
            this.dg.Rows[0].Cells[0].Value = "flash name";
            this.dg.Rows[0].Cells[1].Value = "gd25q40";
            this.dg.Rows.Add();
            this.dg.Rows[1].Cells[0].Value = "flash id";
            this.dg.Rows[1].Cells[1].Value = 1261768;
            this.dg.Rows[1].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[2].Cells[0].Value = "sr bytes";
            this.dg.Rows[2].Cells[1].Value = 2;
            this.dg.Rows.Add();
            this.dg.Rows[3].Cells[0].Value = "page size";
            this.dg.Rows[3].Cells[1].Value = 256;
            this.dg.Rows.Add();
            this.dg.Rows[4].Cells[0].Value = "cmd: read sr";
            this.dg.Rows[4].Cells[1].Value = 5;
            this.dg.Rows[4].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[5].Cells[0].Value = "cmd: write enable";
            this.dg.Rows[5].Cells[1].Value = 6;
            this.dg.Rows[5].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[6].Cells[0].Value = "cmd: write disable";
            this.dg.Rows[6].Cells[1].Value = 4;
            this.dg.Rows[6].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[7].Cells[0].Value = "cmd: write sr ena";
            this.dg.Rows[7].Cells[1].Value = 80;
            this.dg.Rows[7].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[8].Cells[0].Value = "cmd: write sr";
            this.dg.Rows[8].Cells[1].Value = 1;
            this.dg.Rows[8].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[9].Cells[0].Value = "cmd: chip erase";
            this.dg.Rows[9].Cells[1].Value = 199;
            this.dg.Rows[9].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[10].Cells[0].Value = "cmd: sector erase";
            this.dg.Rows[10].Cells[1].Value = 32;
            this.dg.Rows[10].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[11].Cells[0].Value = "cmd: page program";
            this.dg.Rows[11].Cells[1].Value = 2;
            this.dg.Rows[11].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[12].Cells[0].Value = "flash boot offset";
            this.dg.Rows[12].Cells[1].Value = 0;
            this.dg.Rows[12].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[13].Cells[0].Value = "flash boot length";
            this.dg.Rows[13].Cells[1].Value = 0;
            this.dg.Rows[13].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[14].Cells[0].Value = "partition 1 offset";
            this.dg.Rows[14].Cells[1].Value = 0;
            this.dg.Rows[14].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[15].Cells[0].Value = "partition 1 length";
            this.dg.Rows[15].Cells[1].Value = 0;
            this.dg.Rows[15].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[16].Cells[0].Value = "partition 2 offset";
            this.dg.Rows[16].Cells[1].Value = 0;
            this.dg.Rows[16].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[17].Cells[0].Value = "partition 2 length";
            this.dg.Rows[17].Cells[1].Value = 0;
            this.dg.Rows[17].Cells[1].Style.Format = "x";
            this.dg.Rows.Add();
            this.dg.Rows[18].Cells[0].Value = "flash size";
            this.dg.Rows[18].Cells[1].Value = 524288;
            this.dg.Rows[18].Cells[1].Style.Format = "x";
            this.main = Main.Main_Form;
            if (this.main.g_sel_usb_path)
            {
                this.sel_usb_path.Checked = true;
            }
            else
            {
                this.sel_usb_path.Checked = false;
            }
            if (this.main.g_force_def_flash)
            {
                this.force_def_flash.Checked = true;
            }
            else
            {
                this.force_def_flash.Checked = false;
            }
            Console.WriteLine(">>>" + this.main.Mcu.FLASH_ID.ToString());
        }

        // Token: 0x0600013E RID: 318 RVA: 0x00010278 File Offset: 0x0000E478
        private void button1_Click(object sender, EventArgs e)
        {
            uint tmp32 = 0U;
            flash add = new flash();
            add.flash_name = this.dg.Rows[0].Cells[1].Value.ToString();
            if (!uint.TryParse(this.dg.Rows[1].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.flash_id = tmp32;
            if (!uint.TryParse(this.dg.Rows[2].Cells[1].Value.ToString(), NumberStyles.Integer, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.flash_sr_bytes = tmp32;
            if (!uint.TryParse(this.dg.Rows[3].Cells[1].Value.ToString(), NumberStyles.Integer, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.flash_page_size = tmp32;
            if (!uint.TryParse(this.dg.Rows[18].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.flash_size = tmp32;
            if (!uint.TryParse(this.dg.Rows[4].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.cmd_rd_sr = (byte)tmp32;
            if (!uint.TryParse(this.dg.Rows[5].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.cmd_wr_en = (byte)tmp32;
            if (!uint.TryParse(this.dg.Rows[6].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.cmd_wr_dis = (byte)tmp32;
            if (!uint.TryParse(this.dg.Rows[7].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.cmd_wr_sr_en = (byte)tmp32;
            if (!uint.TryParse(this.dg.Rows[8].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.cmd_wr_sr = (byte)tmp32;
            if (!uint.TryParse(this.dg.Rows[9].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.cmd_chip_erase = (byte)tmp32;
            if (!uint.TryParse(this.dg.Rows[10].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.cmd_sector_erase = (byte)tmp32;
            if (!uint.TryParse(this.dg.Rows[11].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.cmd_page_program = (byte)tmp32;
            if (!uint.TryParse(this.dg.Rows[12].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.flash_boot_offset = tmp32;
            if (!uint.TryParse(this.dg.Rows[13].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.flash_boot_length = tmp32;
            if (!uint.TryParse(this.dg.Rows[14].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.flash_partition_1_offset = tmp32;
            if (!uint.TryParse(this.dg.Rows[15].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.flash_partition_1_length = tmp32;
            if (!uint.TryParse(this.dg.Rows[16].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.flash_partition_2_offset = tmp32;
            if (!uint.TryParse(this.dg.Rows[17].Cells[1].Value.ToString(), NumberStyles.HexNumber, null, out tmp32))
            {
                MessageBox.Show("value type not correct!");
            }
            add.flash_partition_2_length = tmp32;
            flash[] tmp33 = JsonConvert.DeserializeObject<flash[]>(File.ReadAllText("./flash_config.json"));
            int cnt = 1;
            if (tmp33 != null)
            {
                cnt = tmp33.Length + 1;
            }
            flash[] final = new flash[cnt];
            for (int i = 0; i < cnt; i++)
            {
                if (i + 1 == cnt)
                {
                    final[i] = add;
                }
                else
                {
                    final[i] = tmp33[i];
                }
            }
            string jsonOutput = JsonConvert.SerializeObject(final, Formatting.Indented);
            File.WriteAllText("./flash_config.json", jsonOutput);
        }

        // Token: 0x0600013F RID: 319 RVA: 0x00010823 File Offset: 0x0000EA23
        private void sel_usb_path_CheckedChanged(object sender, EventArgs e)
        {
            if (this.main.g_sel_usb_path != this.sel_usb_path.Checked)
            {
                this.main.g_sel_usb_path = this.sel_usb_path.Checked;
                this.main.save_config();
            }
        }

        // Token: 0x06000140 RID: 320 RVA: 0x0001085E File Offset: 0x0000EA5E
        private void force_def_flash_CheckedChanged(object sender, EventArgs e)
        {
            if (this.main.g_force_def_flash != this.force_def_flash.Checked)
            {
                this.main.g_force_def_flash = this.force_def_flash.Checked;
                this.main.save_config();
            }
        }

        // Token: 0x0400017F RID: 383
        private Main main;
    }
}
