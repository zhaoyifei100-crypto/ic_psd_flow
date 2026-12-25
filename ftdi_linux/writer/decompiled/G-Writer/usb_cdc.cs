using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace G_Writer
{
    // Token: 0x0200000C RID: 12
    public class usb_cdc
    {
        // Token: 0x06000143 RID: 323 RVA: 0x00010D70 File Offset: 0x0000EF70
        public usb_cdc()
        {
            string portName = this.Find();
            if (portName != "no found")
            {
                this._port = new SerialPort(portName, 115200, Parity.None, 8);
                this._port.ReceivedBytesThreshold = 1;
                this._port.WriteBufferSize = 300;
                this._port.Encoding = Encoding.ASCII;
                this._port.Open();
                this._port.DiscardInBuffer();
                this._port.DiscardOutBuffer();
                this._port.DataReceived += this.DataReceived;
                return;
            }
            this._port = null;
        }

        // Token: 0x06000144 RID: 324 RVA: 0x00010E28 File Offset: 0x0000F028
        public bool DataSend(byte[] data)
        {
            if (this._port.IsOpen)
            {
                try
                {
                    this.cnt = 0;
                    Thread.Sleep(5);
                    this._port.Write(data, 0, data.Length);
                    Console.Write(string.Concat(new string[]
                    {
                        "\r\nWrite port(",
                        data.Length.ToString(),
                        "):",
                        this._port.PortName,
                        "\r\n"
                    }));
                    return true;
                }
                catch (Exception)
                {
                    return false;
                }
                return false;
            }
            return false;
        }

        // Token: 0x06000145 RID: 325 RVA: 0x00010EC0 File Offset: 0x0000F0C0
        private void DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            int dataLength = this._port.BytesToRead;
            byte[] data = new byte[dataLength];
            int nbrDataRead = this._port.Read(data, 0, dataLength);
            if (nbrDataRead == 0)
            {
                return;
            }
            this.is_receiver = true;
            Console.Write(nbrDataRead.ToString("X2") + ": ");
            for (int i = 0; i < nbrDataRead; i++)
            {
                this.buffer[this.cnt] = data[i];
                int num = this.cnt;
                this.cnt = num + 1;
                if (num > 4095)
                {
                    this.cnt = 0;
                }
                Console.Write(data[i].ToString("X2") + ", ");
            }
            Console.Write("\r\n");
            this.is_receiver = false;
        }

        // Token: 0x06000146 RID: 326 RVA: 0x00010F84 File Offset: 0x0000F184
        private string Find()
        {
            List<string> names = this.ComPortNames("1E00", "");
            List<string> names2 = this.ComPortNames("057E", "");
            List<string> names3 = this.ComPortNames("3679", "");
            Console.WriteLine(names.Count.ToString());
            Console.WriteLine(names2.Count.ToString());
            Console.WriteLine(names3.Count.ToString());
            if (names3.Count > 0)
            {
                foreach (string s in SerialPort.GetPortNames())
                {
                    if (names3.Contains(s))
                    {
                        Console.WriteLine("My Arduino port is " + s);
                        return s;
                    }
                }
            }
            if (names.Count > 0)
            {
                foreach (string s2 in SerialPort.GetPortNames())
                {
                    if (names.Contains(s2))
                    {
                        Console.WriteLine("My Arduino port is " + s2);
                        return s2;
                    }
                }
            }
            if (names2.Count > 0)
            {
                foreach (string s3 in SerialPort.GetPortNames())
                {
                    if (names2.Contains(s3))
                    {
                        Console.WriteLine("My Arduino port is " + s3);
                        return s3;
                    }
                }
            }
            Console.WriteLine("No COM ports found");
            return "no found";
        }

        // Token: 0x06000147 RID: 327 RVA: 0x000110D8 File Offset: 0x0000F2D8
        private List<string> ComPortNames(string VID, string PID)
        {
            Regex _rx = new Regex(string.Format("^VID_{0}.PID_{1}", VID, PID), RegexOptions.IgnoreCase);
            List<string> comports = new List<string>();
            RegistryKey rk2 = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Enum");
            foreach (string s3 in rk2.GetSubKeyNames())
            {
                RegistryKey rk3 = rk2.OpenSubKey(s3);
                foreach (string s4 in rk3.GetSubKeyNames())
                {
                    if (_rx.Match(s4).Success)
                    {
                        RegistryKey rk4 = rk3.OpenSubKey(s4);
                        foreach (string s5 in rk4.GetSubKeyNames())
                        {
                            RegistryKey rk5 = rk4.OpenSubKey(s5).OpenSubKey("Device Parameters");
                            comports.Add((string)rk5.GetValue("PortName"));
                        }
                    }
                }
            }
            return comports;
        }

        // Token: 0x06000148 RID: 328 RVA: 0x000111CC File Offset: 0x0000F3CC
        public bool enter_update()
        {
            byte[] seq = new byte[] { 90, 165, 85, 170, 85, 80, 68, 84 };
            if (!this.DataSend(seq))
            {
                return false;
            }
            int time = Environment.TickCount;
            while (Math.Abs(Environment.TickCount - time) < 1000)
            {
                if (this.cnt > 0)
                {
                    this.cnt = 0;
                    if (this.buffer[0] == 160)
                    {
                        return true;
                    }
                    if (this.buffer[0] == 0)
                    {
                        return false;
                    }
                }
            }
            return false;
        }

        // Token: 0x06000149 RID: 329 RVA: 0x00011240 File Offset: 0x0000F440
        public bool exit_update()
        {
            byte[] seq = new byte[] { 204, 10, 51 };
            if (!this.DataSend(seq))
            {
                return false;
            }
            int time = Environment.TickCount;
            while (Math.Abs(Environment.TickCount - time) < 1000)
            {
                if (this.cnt > 0)
                {
                    this.cnt = 0;
                    if (this.buffer[0] == 160)
                    {
                        return true;
                    }
                    if (this.buffer[0] == 0)
                    {
                        return false;
                    }
                }
            }
            return false;
        }

        // Token: 0x0600014A RID: 330 RVA: 0x000112B4 File Offset: 0x0000F4B4
        public bool rd_flashid(ref uint id)
        {
            byte[] seq = new byte[] { 204, 1, 51 };
            if (!this.DataSend(seq))
            {
                return false;
            }
            int time = Environment.TickCount;
            while (Math.Abs(Environment.TickCount - time) < 1000)
            {
                if (this.cnt > 3)
                {
                    this.cnt = 0;
                    if (this.buffer[0] == 160)
                    {
                        id = (uint)this.buffer[1];
                        id |= (uint)((uint)this.buffer[2] << 8);
                        id |= (uint)((uint)this.buffer[3] << 16);
                        Console.WriteLine("dbg: " + this.buffer[1].ToString("X2") + this.buffer[2].ToString("X2") + this.buffer[3].ToString("X2"));
                        return true;
                    }
                    if (this.buffer[0] == 0)
                    {
                        return false;
                    }
                }
            }
            return false;
        }

        // Token: 0x0600014B RID: 331 RVA: 0x000113AC File Offset: 0x0000F5AC
        public bool rd_flashdata(uint offset, byte len, ref byte[] value)
        {
            byte[] seq = new byte[] { 204, 2, 51 };
            if (!this.DataSend(seq))
            {
                return false;
            }
            int time = Environment.TickCount;
            bool next = false;
            while (Math.Abs(Environment.TickCount - time) < 1000)
            {
                if (this.cnt > 0)
                {
                    this.cnt = 0;
                    if (this.buffer[0] == 160)
                    {
                        next = true;
                        break;
                    }
                    if (this.buffer[0] == 0)
                    {
                        return false;
                    }
                }
            }
            if (next)
            {
                if (len == 0)
                {
                    return true;
                }
                byte[] cmd = new byte[6];
                cmd[0] = (byte)offset;
                cmd[1] = (byte)(offset >> 8);
                cmd[2] = (byte)(offset >> 16);
                cmd[3] = (byte)(offset >> 24);
                cmd[4] = len;
                cmd[5] = cmd[0] + cmd[1] + cmd[2] + cmd[3] + cmd[4];
                if (!this.DataSend(cmd))
                {
                    return false;
                }
                time = Environment.TickCount;
                while (Math.Abs(Environment.TickCount - time) < 1000)
                {
                    if (this.cnt >= (int)len)
                    {
                        if (this.cnt == (int)len)
                        {
                            this.cnt = 0;
                            for (int i = 0; i < (int)len; i++)
                            {
                                value[i] = this.buffer[i];
                            }
                            return true;
                        }
                        this.cnt = 0;
                        return false;
                    }
                }
            }
            return false;
        }

        // Token: 0x0600014C RID: 332 RVA: 0x000114D4 File Offset: 0x0000F6D4
        public bool rd_flashsr(ref byte sr)
        {
            byte[] seq = new byte[] { 204, 3, 51 };
            if (!this.DataSend(seq))
            {
                return false;
            }
            int time = Environment.TickCount;
            while (Math.Abs(Environment.TickCount - time) < 1000)
            {
                if (this.cnt > 0)
                {
                    if (this.cnt == 1)
                    {
                        sr = this.buffer[0];
                        return true;
                    }
                    this.cnt = 0;
                    return false;
                }
            }
            return false;
        }

        // Token: 0x0600014D RID: 333 RVA: 0x00011544 File Offset: 0x0000F744
        public bool wr_flashsr(byte sr)
        {
            byte[] array = new byte[] { 204, 4, 51, 0 };
            array[3] = sr;
            byte[] seq = array;
            if (!this.DataSend(seq))
            {
                return false;
            }
            int time = Environment.TickCount;
            while (Math.Abs(Environment.TickCount - time) < 1000)
            {
                if (this.cnt > 0)
                {
                    this.cnt = 0;
                    if (this.buffer[0] == 160)
                    {
                        return true;
                    }
                    if (this.buffer[0] == 0)
                    {
                        return false;
                    }
                }
            }
            return false;
        }

        // Token: 0x0600014E RID: 334 RVA: 0x000115BC File Offset: 0x0000F7BC
        public bool erase_flashblock(uint offset, uint endaddr)
        {
            byte[] seq = new byte[] { 204, 5, 51 };
            Console.WriteLine("1");
            if (!this.DataSend(seq))
            {
                return false;
            }
            Console.WriteLine("2");
            int time = Environment.TickCount;
            bool next = false;
            while (Math.Abs(Environment.TickCount - time) < 1000)
            {
                if (this.cnt > 0)
                {
                    this.cnt = 0;
                    if (this.buffer[0] == 160)
                    {
                        next = true;
                        break;
                    }
                    if (this.buffer[0] == 0)
                    {
                        return false;
                    }
                }
            }
            Console.WriteLine("3 = " + next.ToString());
            if (next)
            {
                byte[] cmd = new byte[9];
                cmd[0] = (byte)offset;
                cmd[1] = (byte)(offset >> 8);
                cmd[2] = (byte)(offset >> 16);
                cmd[3] = (byte)(offset >> 24);
                cmd[4] = (byte)endaddr;
                cmd[5] = (byte)(endaddr >> 8);
                cmd[6] = (byte)(endaddr >> 16);
                cmd[7] = (byte)(endaddr >> 24);
                cmd[8] = cmd[0] + cmd[1] + cmd[2] + cmd[3] + cmd[4] + cmd[5] + cmd[6] + cmd[7];
                if (!this.DataSend(cmd))
                {
                    return false;
                }
                time = Environment.TickCount;
                while (Math.Abs(Environment.TickCount - time) < 3000)
                {
                    if (this.cnt > 0)
                    {
                        this.cnt = 0;
                        if (this.buffer[0] == 160)
                        {
                            return true;
                        }
                        if (this.buffer[0] == 0)
                        {
                            return false;
                        }
                    }
                }
            }
            return false;
        }

        // Token: 0x0600014F RID: 335 RVA: 0x0001171C File Offset: 0x0000F91C
        public bool enter_program_page(uint offset, uint endaddr)
        {
            byte[] seq = new byte[] { 204, 6, 51 };
            Console.WriteLine("@1");
            if (!this.DataSend(seq))
            {
                return false;
            }
            Console.WriteLine("@2");
            int time = Environment.TickCount;
            bool next = false;
            this.cnt = 0;
            while (Math.Abs(Environment.TickCount - time) < 1000)
            {
                if (this.cnt > 0)
                {
                    this.cnt = 0;
                    if (this.buffer[0] == 160)
                    {
                        next = true;
                        break;
                    }
                    if (this.buffer[0] == 0)
                    {
                        Console.WriteLine("NACK");
                        return false;
                    }
                }
            }
            Console.WriteLine("@3");
            if (next)
            {
                Console.WriteLine("s " + offset.ToString("X") + ", e " + endaddr.ToString("X"));
                byte[] cmd = new byte[10];
                cmd[0] = (byte)offset;
                cmd[1] = (byte)(offset >> 8);
                cmd[2] = (byte)(offset >> 16);
                cmd[3] = (byte)(offset >> 24);
                cmd[4] = (byte)endaddr;
                cmd[5] = (byte)(endaddr >> 8);
                cmd[6] = (byte)(endaddr >> 16);
                cmd[7] = (byte)(endaddr >> 24);
                cmd[8] = 0;
                cmd[9] = cmd[0] + cmd[1] + cmd[2] + cmd[3] + cmd[4] + cmd[5] + cmd[6] + cmd[7] + cmd[8];
                if (!this.DataSend(cmd))
                {
                    return false;
                }
                time = Environment.TickCount;
                while (Math.Abs(Environment.TickCount - time) < 3000)
                {
                    if (this.cnt > 0)
                    {
                        this.cnt = 0;
                        if (this.buffer[0] == 160)
                        {
                            return true;
                        }
                        if (this.buffer[0] == 0)
                        {
                            return false;
                        }
                    }
                }
            }
            return false;
        }

        // Token: 0x06000150 RID: 336 RVA: 0x000118B4 File Offset: 0x0000FAB4
        public bool continue_program_page(byte[] value, ref uint crc)
        {
            byte[] byte64 = new byte[64];
            bool next = false;
            for (int idx = 0; idx < 256; idx += 64)
            {
                Console.Write("send: ");
                for (int i = 0; i < 64; i++)
                {
                    byte64[i] = value[i + idx];
                    Console.Write(byte64[i].ToString("X2") + ", ");
                }
                Console.Write("\r\n");
                if (!this.DataSend(byte64))
                {
                    return false;
                }
                int time = Environment.TickCount;
                while (Math.Abs(Environment.TickCount - time) < 1000)
                {
                    if ((this.cnt > 0 && idx < 192) || this.cnt > 4)
                    {
                        this.cnt = 0;
                        if (this.buffer[0] == 160)
                        {
                            next = true;
                            break;
                        }
                        if (this.buffer[0] == 0)
                        {
                            return false;
                        }
                    }
                }
                if (!next)
                {
                    return false;
                }
                next = false;
            }
            Console.WriteLine(string.Concat(new string[]
            {
                "crc ",
                this.buffer[1].ToString("X2"),
                this.buffer[2].ToString("X2"),
                this.buffer[3].ToString("X2"),
                this.buffer[4].ToString("X2")
            }));
            crc = (uint)this.buffer[1];
            crc |= (uint)((uint)this.buffer[2] << 8);
            crc |= (uint)((uint)this.buffer[3] << 16);
            crc |= (uint)((uint)this.buffer[4] << 24);
            return true;
        }

        // Token: 0x04000187 RID: 391
        public SerialPort _port;

        // Token: 0x04000188 RID: 392
        public byte[] buffer = new byte[4096];

        // Token: 0x04000189 RID: 393
        public int cnt;

        // Token: 0x0400018A RID: 394
        public bool is_receiver;

        // Token: 0x0200002C RID: 44
        public enum SYS_UPDT_MSGs : byte
        {
            // Token: 0x040002BB RID: 699
            GET_STATE,
            // Token: 0x040002BC RID: 700
            RD_FLASHID,
            // Token: 0x040002BD RID: 701
            RD_FLASHDATA,
            // Token: 0x040002BE RID: 702
            RD_FLASHSR,
            // Token: 0x040002BF RID: 703
            WR_FLASHSR,
            // Token: 0x040002C0 RID: 704
            ERASE_BLOCK,
            // Token: 0x040002C1 RID: 705
            PROG_PAGE,
            // Token: 0x040002C2 RID: 706
            SET_CMDS,
            // Token: 0x040002C3 RID: 707
            VERIFY_BLOCK,
            // Token: 0x040002C4 RID: 708
            PROG_PAGE_COMTINUE,
            // Token: 0x040002C5 RID: 709
            EXIT,
            // Token: 0x040002C6 RID: 710
            TEST
        }
    }
}
