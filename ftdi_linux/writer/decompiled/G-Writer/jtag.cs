using System;
using System.Runtime.InteropServices;
using System.Threading;
using FTD2XX_NET;

namespace G_Writer
{
    // Token: 0x02000007 RID: 7
    public class jtag
    {
        // Token: 0x0600005F RID: 95 RVA: 0x000046B0 File Offset: 0x000028B0
        public jtag(uint clk)
        {
            byte[] array = new byte[8];
            array[0] = 7;
            this.seq_2 = array;
            this.seq_3 = new byte[] { 3, 1, 1, 0 };
            this.seq_4 = new byte[] { 7, 1, 1, 1, 0, 1, 0, 0 };
            byte[] array2 = new byte[4];
            array2[0] = 3;
            array2[1] = 1;
            this.seq_5 = array2;
            this.seq_6 = new byte[] { 5, 1, 1, 1, 0, 0 };
            byte[] array3 = new byte[3];
            array3[0] = 2;
            array3[1] = 1;
            this.seq_7 = array3;
            this.seq_8 = new byte[] { 7, 0, 1, 0, 1, 0, 0, 0 };
            this.seq_9 = new byte[] { 4, 1, 0, 1, 0 };
            byte[] array4 = new byte[2];
            array4[0] = 1;
            this.seq_10 = array4;
            this.seq_11 = new byte[] { 6, 1, 1, 1, 0, 1, 0 };
            this.seq_12 = new byte[] { 7, 1, 1, 0, 1, 1, 0, 0 };
            this.seq_13 = new byte[] { 4, 1, 1, 0, 0 };
            this.seq_14 = new byte[] { 6, 1, 1, 1, 1, 0, 0 };
            this.seq_15 = new byte[] { 7, 0, 1, 1, 0, 1, 0, 0 };
            this.seq_16 = new byte[] { 5, 1, 1, 0, 1, 0 };
            this.seq_17 = new byte[] { 7, 1, 1, 1, 1, 0, 1, 0 };
            base..ctor();
            this.myFtdiDevice = new FTDI();
            if (clk == 0U)
            {
                this.JtagFreq = 1000000U;
                return;
            }
            this.JtagFreq = clk;
        }

        // Token: 0x06000060 RID: 96 RVA: 0x00004878 File Offset: 0x00002A78
        ~jtag()
        {
            this.myFtdiDevice.Close();
        }

        // Token: 0x06000061 RID: 97
        [DllImport("kernel32.dll ")]
        private static extern bool QueryPerformanceCounter(ref long lpPerformanceCount);

        // Token: 0x06000062 RID: 98
        [DllImport("kernel32")]
        private static extern bool QueryPerformanceFrequency(ref long PerformanceFrequency);

        // Token: 0x06000063 RID: 99 RVA: 0x000048AC File Offset: 0x00002AAC
        public void Delay1uS(long delaytimer)
        {
            long stop_t = 0L;
            long start_t = 0L;
            long freq = 0L;
            long i = 0L;
            jtag.QueryPerformanceFrequency(ref freq);
            long count = delaytimer * freq / 1000000L;
            jtag.QueryPerformanceCounter(ref start_t);
            while (i < count)
            {
                jtag.QueryPerformanceCounter(ref stop_t);
                i = stop_t - start_t;
            }
        }

        // Token: 0x06000064 RID: 100 RVA: 0x000048F4 File Offset: 0x00002AF4
        public FTDI.FT_STATUS ReadGPIO(ref byte value)
        {
            byte[] inputbuffer = new byte[10];
            uint bytesTransfered = 0U;
            int bytesToTransfer = 0;
            byte[] buffer = new byte[2];
            buffer[bytesToTransfer++] = 131;
            buffer[bytesToTransfer++] = 135;
            FTDI.FT_STATUS status = this.myFtdiDevice.Write(buffer, bytesToTransfer, ref bytesTransfered);
            bytesToTransfer = 1;
            bytesTransfered = 0U;
            status = this.myFtdiDevice.Read(inputbuffer, 1U, ref bytesTransfered);
            if ((long)bytesToTransfer != (long)((ulong)bytesTransfered))
            {
                status = FTDI.FT_STATUS.FT_IO_ERROR;
            }
            value = inputbuffer[0];
            return status;
        }

        // Token: 0x06000065 RID: 101 RVA: 0x00004964 File Offset: 0x00002B64
        public bool HandShake()
        {
            this.Delay1uS(120L);
            int i;
            for (i = 0; i < 1000; i++)
            {
                this.Delay1uS(100L);
                byte data = 0;
                this.ReadGPIO(ref data);
                if ((data & 1) == 1)
                {
                    break;
                }
            }
            if (i == 1000)
            {
                return false;
            }
            this.Delay1uS(50L);
            return true;
        }

        // Token: 0x06000066 RID: 102 RVA: 0x000049B8 File Offset: 0x00002BB8
        public FTDI.FT_STATUS EmptyDeviceInputBuff()
        {
            byte[] buffer = new byte[4096];
            uint bytesInInputBuf = 0U;
            uint numOfBytesRead = 0U;
            FTDI.FT_STATUS status = this.myFtdiDevice.GetRxBytesAvailable(ref bytesInInputBuf);
            if (bytesInInputBuf > 0U)
            {
                do
                {
                    if (bytesInInputBuf > 4096U)
                    {
                        status = this.myFtdiDevice.Read(buffer, 4096U, ref numOfBytesRead);
                        bytesInInputBuf -= numOfBytesRead;
                    }
                    else
                    {
                        status = this.myFtdiDevice.Read(buffer, bytesInInputBuf, ref numOfBytesRead);
                        bytesInInputBuf -= numOfBytesRead;
                    }
                }
                while (status == FTDI.FT_STATUS.FT_OK && bytesInInputBuf != 0U);
            }
            return status;
        }

        // Token: 0x06000067 RID: 103 RVA: 0x00004A24 File Offset: 0x00002C24
        public FTDI.FT_STATUS SendReceiveCmdFromMPSSE(uint echoCmdFlag, byte ecoCmd, ref uint cmdEchoed)
        {
            uint bytesInInputBuf = 0U;
            uint numOfBytesRead = 0U;
            uint bytesWritten = 0U;
            uint cmdResponse = 0U;
            int loopCounter = 0;
            byte[] readbuffer = new byte[4096];
            byte[] wbuff = new byte[1];
            cmdEchoed = 0U;
            wbuff[0] = ecoCmd;
            FTDI.FT_STATUS status;
            if (echoCmdFlag == 0U)
            {
                status = this.myFtdiDevice.Write(wbuff, 1, ref bytesWritten);
            }
            for (;;)
            {
                if (echoCmdFlag == 1U)
                {
                    status = this.myFtdiDevice.Write(wbuff, 1, ref bytesWritten);
                }
                status = this.myFtdiDevice.GetRxBytesAvailable(ref bytesInInputBuf);
                this.Sleep(1);
                if (bytesInInputBuf > 0U)
                {
                    if (bytesInInputBuf > 4096U)
                    {
                        break;
                    }
                    status = this.myFtdiDevice.Read(readbuffer, bytesInInputBuf, ref numOfBytesRead);
                    if (numOfBytesRead > 0U)
                    {
                        uint byteCounter = 0U;
                        do
                        {
                            if (byteCounter <= numOfBytesRead - 1U)
                            {
                                if (readbuffer[(int)byteCounter] == 250)
                                {
                                    cmdResponse = 250U;
                                }
                                else
                                {
                                    if (cmdResponse == 250U && readbuffer[(int)byteCounter] == ecoCmd)
                                    {
                                        cmdEchoed = 1U;
                                    }
                                    cmdResponse = 0U;
                                }
                            }
                            byteCounter += 1U;
                        }
                        while (byteCounter < bytesInInputBuf && cmdEchoed == 0U);
                    }
                }
                loopCounter++;
                if ((long)loopCounter > 4096L)
                {
                    goto Block_11;
                }
                if (cmdEchoed != 0U || status != FTDI.FT_STATUS.FT_OK)
                {
                    return status;
                }
            }
            return FTDI.FT_STATUS.FT_INSUFFICIENT_RESOURCES;
            Block_11:
            status = FTDI.FT_STATUS.FT_OTHER_ERROR;
            return status;
        }

        // Token: 0x06000068 RID: 104 RVA: 0x00004B20 File Offset: 0x00002D20
        public FTDI.FT_STATUS SyncMPSSE()
        {
            uint cmdEchoed = 0U;
            FTDI.FT_STATUS status = this.EmptyDeviceInputBuff();
            status = this.SendReceiveCmdFromMPSSE(1U, 170, ref cmdEchoed);
            if (cmdEchoed == 1U)
            {
                status = this.SendReceiveCmdFromMPSSE(0U, 171, ref cmdEchoed);
                if (cmdEchoed != 1U)
                {
                    status = FTDI.FT_STATUS.FT_OTHER_ERROR;
                }
            }
            else
            {
                status = FTDI.FT_STATUS.FT_OTHER_ERROR;
            }
            return status;
        }

        // Token: 0x06000069 RID: 105 RVA: 0x00004B68 File Offset: 0x00002D68
        public FTDI.FT_STATUS SetClock(uint clock)
        {
            byte[] inputbuffer = new byte[10];
            uint bytesWritten = 0U;
            int bufIdx = 0;
            uint value;
            if (this.current_device == 1)
            {
                value = 6000000U / clock - 1U;
            }
            else
            {
                value = 12U;
                Console.WriteLine(">>>FTDI2232D");
            }
            byte valueL = (byte)value;
            byte valueH = (byte)(value >> 8);
            inputbuffer[bufIdx++] = 134;
            inputbuffer[bufIdx++] = valueL;
            inputbuffer[bufIdx++] = valueH;
            return this.myFtdiDevice.Write(inputbuffer, bufIdx, ref bytesWritten);
        }

        // Token: 0x0600006A RID: 106 RVA: 0x00004BDC File Offset: 0x00002DDC
        public FTDI.FT_STATUS SetGPIOLow(byte value, byte direction)
        {
            byte[] inputbuffer = new byte[10];
            uint bytesWritten = 0U;
            int bufIdx = 0;
            inputbuffer[bufIdx++] = 128;
            inputbuffer[bufIdx++] = value;
            inputbuffer[bufIdx++] = direction;
            return this.myFtdiDevice.Write(inputbuffer, bufIdx, ref bytesWritten);
        }

        // Token: 0x0600006B RID: 107 RVA: 0x00004C20 File Offset: 0x00002E20
        public void TCK_TMS_OUT(byte tck, byte tms)
        {
            byte tmp = 0;
            byte[] array = this.ftOutBuff;
            uint num = this.push_idx;
            this.push_idx = num + 1U;
            array[(int)num] = 128;
            if (tck == 1)
            {
                tmp |= 1;
            }
            if (tms == 1)
            {
                tmp |= 2;
            }
            byte[] array2 = this.ftOutBuff;
            num = this.push_idx;
            this.push_idx = num + 1U;
            array2[(int)num] = tmp;
            byte[] array3 = this.ftOutBuff;
            num = this.push_idx;
            this.push_idx = num + 1U;
            array3[(int)num] = 83;
            if (this.current_device == 0 && tms == 1)
            {
                byte[] array4 = this.ftOutBuff;
                num = this.push_idx;
                this.push_idx = num + 1U;
                array4[(int)num] = 128;
                byte[] array5 = this.ftOutBuff;
                num = this.push_idx;
                this.push_idx = num + 1U;
                array5[(int)num] = tmp;
                byte[] array6 = this.ftOutBuff;
                num = this.push_idx;
                this.push_idx = num + 1U;
                array6[(int)num] = 83;
            }
        }

        // Token: 0x0600006C RID: 108 RVA: 0x00004CF0 File Offset: 0x00002EF0
        public void TCK_TMS_IN()
        {
            byte[] array = this.ftOutBuff;
            uint num = this.push_idx;
            this.push_idx = num + 1U;
            array[(int)num] = 128;
            byte[] array2 = this.ftOutBuff;
            num = this.push_idx;
            this.push_idx = num + 1U;
            array2[(int)num] = 0;
            byte[] array3 = this.ftOutBuff;
            num = this.push_idx;
            this.push_idx = num + 1U;
            array3[(int)num] = 81;
            byte[] array4 = this.ftOutBuff;
            num = this.push_idx;
            this.push_idx = num + 1U;
            array4[(int)num] = 34;
            byte[] array5 = this.ftOutBuff;
            num = this.push_idx;
            this.push_idx = num + 1U;
            array5[(int)num] = 0;
            this.pop_idx += 1U;
        }

        // Token: 0x0600006D RID: 109 RVA: 0x00004D90 File Offset: 0x00002F90
        public void TCK_TMS_IN_IGNORE(byte tck)
        {
            byte tmp = 0;
            byte[] array = this.ftOutBuff;
            uint num = this.push_idx;
            this.push_idx = num + 1U;
            array[(int)num] = 128;
            if (tck == 1)
            {
                tmp |= 1;
            }
            byte[] array2 = this.ftOutBuff;
            num = this.push_idx;
            this.push_idx = num + 1U;
            array2[(int)num] = tmp;
            byte[] array3 = this.ftOutBuff;
            num = this.push_idx;
            this.push_idx = num + 1U;
            array3[(int)num] = 81;
        }

        // Token: 0x0600006E RID: 110 RVA: 0x00004DF8 File Offset: 0x00002FF8
        public void jtag_reset()
        {
            byte[] seq = new byte[]
            {
                0, 0, 1, 0, 1, 1, 1, 0, 1, 1,
                1, 0, 1, 1, 1, 0, 1, 1, 1, 0,
                0, 0, 1, 0, 1, 1, 1, 0, 1, 1,
                1, 0, 1, 1, 1, 0, 0, 0, 1, 0,
                0, 0, 1, 0, 0, 1, 1, 1, 0, 1,
                1, 1, 0, 0, 1, 0, 0, 0, 1, 0,
                0, 0, 1, 0, 0, 1, 1, 1, 0, 0,
                1, 0, 0, 0, 1, 0, 0, 0, 1, 0,
                0, 0, 1, 0, 170, 170
            };
            uint noOfBytesTransferred = 0U;
            this.push_idx = 0U;
            this.pop_idx = 0U;
            for (int i = 0; i < 10; i++)
            {
                this.TCK_TMS_OUT(0, 0);
            }
            int j = 0;
            while (seq[j] != 170)
            {
                this.TCK_TMS_OUT(seq[j], seq[j + 1]);
                j += 2;
            }
            this.EmptyDeviceInputBuff();
            if (this.current_device == 0)
            {
                byte[] array = this.ftOutBuff;
                uint num = this.push_idx;
                this.push_idx = num + 1U;
                array[(int)num] = 135;
            }
            this.myFtdiDevice.Write(this.ftOutBuff, this.push_idx, ref noOfBytesTransferred);
            this.myFtdiDevice.Read(this.ftInBuff, this.pop_idx, ref noOfBytesTransferred);
            this.cur_tap_state = 15;
        }

        // Token: 0x0600006F RID: 111 RVA: 0x00004EC8 File Offset: 0x000030C8
        public void tap_state_change_from_irpause(int skip)
        {
            byte[] bits = new byte[8];
            byte b = this.target_tap_state;
            if (b != 2)
            {
                if (b != 3)
                {
                    switch (b)
                    {
                    case 10:
                    {
                        for (int i = 0; i <= (int)this.seq_7[0]; i++)
                        {
                            bits[i] = this.seq_7[i];
                        }
                        break;
                    }
                    case 11:
                    {
                        for (int i = 0; i <= (int)this.seq_10[0]; i++)
                        {
                            bits[i] = this.seq_10[i];
                        }
                        break;
                    }
                    case 12:
                    {
                        for (int i = 0; i <= (int)this.seq_3[0]; i++)
                        {
                            bits[i] = this.seq_3[i];
                        }
                        break;
                    }
                    default:
                    {
                        for (int i = 0; i <= (int)this.seq_1[0]; i++)
                        {
                            bits[i] = this.seq_1[i];
                        }
                        break;
                    }
                    }
                }
                else
                {
                    for (int i = 0; i <= (int)this.seq_11[0]; i++)
                    {
                        bits[i] = this.seq_11[i];
                    }
                }
            }
            else
            {
                for (int i = 0; i <= (int)this.seq_6[0]; i++)
                {
                    bits[i] = this.seq_6[i];
                }
            }
            int cnt = (int)bits[0];
            for (int i = skip; i < cnt; i++)
            {
                this.TCK_TMS_OUT(0, 1);
                this.TCK_TMS_OUT(1, 1);
                this.TCK_TMS_OUT(0, bits[i + 1]);
                this.TCK_TMS_OUT(1, bits[i + 1]);
                this.TCK_TMS_IN_IGNORE(0);
                this.TCK_TMS_IN_IGNORE(1);
            }
        }

        // Token: 0x06000070 RID: 112 RVA: 0x00005018 File Offset: 0x00003218
        public void tap_state_change_from_irshift(int skip)
        {
            byte[] bits = new byte[8];
            byte b = this.target_tap_state;
            if (b != 2)
            {
                if (b != 3)
                {
                    switch (b)
                    {
                    case 10:
                    {
                        for (int i = 0; i <= (int)this.seq_14[0]; i++)
                        {
                            bits[i] = this.seq_14[i];
                        }
                        break;
                    }
                    case 11:
                    {
                        for (int i = 0; i <= (int)this.seq_7[0]; i++)
                        {
                            bits[i] = this.seq_7[i];
                        }
                        break;
                    }
                    case 12:
                    {
                        for (int i = 0; i <= (int)this.seq_3[0]; i++)
                        {
                            bits[i] = this.seq_3[i];
                        }
                        break;
                    }
                    default:
                    {
                        for (int i = 0; i <= (int)this.seq_1[0]; i++)
                        {
                            bits[i] = this.seq_1[i];
                        }
                        break;
                    }
                    }
                }
                else
                {
                    for (int i = 0; i <= (int)this.seq_11[0]; i++)
                    {
                        bits[i] = this.seq_11[i];
                    }
                }
            }
            else
            {
                for (int i = 0; i <= (int)this.seq_6[0]; i++)
                {
                    bits[i] = this.seq_6[i];
                }
            }
            int cnt = (int)bits[0];
            for (int i = skip; i < cnt; i++)
            {
                this.TCK_TMS_OUT(0, 1);
                this.TCK_TMS_OUT(1, 1);
                this.TCK_TMS_OUT(0, bits[i + 1]);
                this.TCK_TMS_OUT(1, bits[i + 1]);
                this.TCK_TMS_IN_IGNORE(0);
                this.TCK_TMS_IN_IGNORE(1);
            }
        }

        // Token: 0x06000071 RID: 113 RVA: 0x00005168 File Offset: 0x00003368
        public void tap_state_change_from_drshift(int skip)
        {
            byte[] bits = new byte[8];
            byte b = this.target_tap_state;
            if (b != 2)
            {
                if (b != 3)
                {
                    switch (b)
                    {
                    case 10:
                    {
                        for (int i = 0; i <= (int)this.seq_14[0]; i++)
                        {
                            bits[i] = this.seq_14[i];
                        }
                        break;
                    }
                    case 11:
                    {
                        for (int i = 0; i <= (int)this.seq_17[0]; i++)
                        {
                            bits[i] = this.seq_17[i];
                        }
                        break;
                    }
                    case 12:
                    {
                        for (int i = 0; i <= (int)this.seq_3[0]; i++)
                        {
                            bits[i] = this.seq_3[i];
                        }
                        break;
                    }
                    default:
                    {
                        for (int i = 0; i <= (int)this.seq_1[0]; i++)
                        {
                            bits[i] = this.seq_1[i];
                        }
                        break;
                    }
                    }
                }
                else
                {
                    for (int i = 0; i <= (int)this.seq_7[0]; i++)
                    {
                        bits[i] = this.seq_7[i];
                    }
                }
            }
            else
            {
                for (int i = 0; i <= (int)this.seq_6[0]; i++)
                {
                    bits[i] = this.seq_6[i];
                }
            }
            int cnt = (int)bits[0];
            for (int i = skip; i < cnt; i++)
            {
                this.TCK_TMS_OUT(0, 1);
                this.TCK_TMS_OUT(1, 1);
                this.TCK_TMS_OUT(0, bits[i + 1]);
                this.TCK_TMS_OUT(1, bits[i + 1]);
                this.TCK_TMS_IN_IGNORE(0);
                this.TCK_TMS_IN_IGNORE(1);
            }
        }

        // Token: 0x06000072 RID: 114 RVA: 0x000052B8 File Offset: 0x000034B8
        public void tap_state_change_from_drpause(int skip)
        {
            byte[] bits = new byte[8];
            byte b = this.target_tap_state;
            if (b != 2)
            {
                if (b != 3)
                {
                    switch (b)
                    {
                    case 10:
                    {
                        for (int i = 0; i <= (int)this.seq_14[0]; i++)
                        {
                            bits[i] = this.seq_14[i];
                        }
                        break;
                    }
                    case 11:
                    {
                        for (int i = 0; i <= (int)this.seq_17[0]; i++)
                        {
                            bits[i] = this.seq_17[i];
                        }
                        break;
                    }
                    case 12:
                    {
                        for (int i = 0; i <= (int)this.seq_3[0]; i++)
                        {
                            bits[i] = this.seq_3[i];
                        }
                        break;
                    }
                    default:
                    {
                        for (int i = 0; i <= (int)this.seq_1[0]; i++)
                        {
                            bits[i] = this.seq_1[i];
                        }
                        break;
                    }
                    }
                }
                else
                {
                    for (int i = 0; i <= (int)this.seq_10[0]; i++)
                    {
                        bits[i] = this.seq_10[i];
                    }
                }
            }
            else
            {
                for (int i = 0; i <= (int)this.seq_7[0]; i++)
                {
                    bits[i] = this.seq_7[i];
                }
            }
            int cnt = (int)bits[0];
            for (int i = skip; i < cnt; i++)
            {
                this.TCK_TMS_OUT(0, 1);
                this.TCK_TMS_OUT(1, 1);
                this.TCK_TMS_OUT(0, bits[i + 1]);
                this.TCK_TMS_OUT(1, bits[i + 1]);
                this.TCK_TMS_IN_IGNORE(0);
                this.TCK_TMS_IN_IGNORE(1);
            }
        }

        // Token: 0x06000073 RID: 115 RVA: 0x00005408 File Offset: 0x00003608
        public void tap_state_change_from_idle(int skip)
        {
            byte[] bits = new byte[8];
            byte b = this.target_tap_state;
            if (b != 2)
            {
                if (b != 3)
                {
                    switch (b)
                    {
                    case 10:
                    {
                        for (int i = 0; i <= (int)this.seq_13[0]; i++)
                        {
                            bits[i] = this.seq_13[i];
                        }
                        break;
                    }
                    case 11:
                    {
                        for (int i = 0; i <= (int)this.seq_16[0]; i++)
                        {
                            bits[i] = this.seq_16[i];
                        }
                        break;
                    }
                    case 12:
                    {
                        for (int i = 0; i <= (int)this.seq_2[0]; i++)
                        {
                            bits[i] = this.seq_2[i];
                        }
                        break;
                    }
                    default:
                    {
                        for (int i = 0; i <= (int)this.seq_1[0]; i++)
                        {
                            bits[i] = this.seq_1[i];
                        }
                        break;
                    }
                    }
                }
                else
                {
                    for (int i = 0; i <= (int)this.seq_9[0]; i++)
                    {
                        bits[i] = this.seq_9[i];
                    }
                }
            }
            else
            {
                for (int i = 0; i <= (int)this.seq_5[0]; i++)
                {
                    bits[i] = this.seq_5[i];
                }
            }
            int cnt = (int)bits[0];
            for (int i = skip; i < cnt; i++)
            {
                this.TCK_TMS_OUT(0, 1);
                this.TCK_TMS_OUT(1, 1);
                this.TCK_TMS_OUT(0, bits[i + 1]);
                this.TCK_TMS_OUT(1, bits[i + 1]);
                this.TCK_TMS_IN_IGNORE(0);
                this.TCK_TMS_IN_IGNORE(1);
            }
        }

        // Token: 0x06000074 RID: 116 RVA: 0x00005558 File Offset: 0x00003758
        public void tap_state_change_from_reset(int skip)
        {
            byte[] bits = new byte[8];
            byte b = this.target_tap_state;
            if (b != 2)
            {
                if (b != 3)
                {
                    switch (b)
                    {
                    case 10:
                    {
                        for (int i = 0; i <= (int)this.seq_12[0]; i++)
                        {
                            bits[i] = this.seq_12[i];
                        }
                        break;
                    }
                    case 11:
                    {
                        for (int i = 0; i <= (int)this.seq_15[0]; i++)
                        {
                            bits[i] = this.seq_15[i];
                        }
                        break;
                    }
                    case 12:
                    {
                        for (int i = 0; i <= (int)this.seq_2[0]; i++)
                        {
                            bits[i] = this.seq_2[i];
                        }
                        break;
                    }
                    default:
                    {
                        for (int i = 0; i <= (int)this.seq_1[0]; i++)
                        {
                            bits[i] = this.seq_1[i];
                        }
                        break;
                    }
                    }
                }
                else
                {
                    for (int i = 0; i <= (int)this.seq_8[0]; i++)
                    {
                        bits[i] = this.seq_8[i];
                    }
                }
            }
            else
            {
                for (int i = 0; i <= (int)this.seq_4[0]; i++)
                {
                    bits[i] = this.seq_4[i];
                }
            }
            int cnt = (int)bits[0];
            for (int i = skip; i < cnt; i++)
            {
                this.TCK_TMS_OUT(0, 1);
                this.TCK_TMS_OUT(1, 1);
                this.TCK_TMS_OUT(0, bits[i + 1]);
                this.TCK_TMS_OUT(1, bits[i + 1]);
                this.TCK_TMS_IN_IGNORE(0);
                this.TCK_TMS_IN_IGNORE(1);
            }
        }

        // Token: 0x06000075 RID: 117 RVA: 0x000056A8 File Offset: 0x000038A8
        public bool tap_state_change(int skip)
        {
            bool result = true;
            byte b = this.cur_tap_state;
            if (b != 2)
            {
                if (b != 3)
                {
                    switch (b)
                    {
                    case 10:
                        this.tap_state_change_from_irshift(skip);
                        return result;
                    case 11:
                        this.tap_state_change_from_irpause(skip);
                        return result;
                    case 12:
                        this.tap_state_change_from_idle(skip);
                        return result;
                    case 15:
                        this.tap_state_change_from_reset(skip);
                        return result;
                    }
                    result = false;
                }
                else
                {
                    this.tap_state_change_from_drpause(skip);
                }
            }
            else
            {
                this.tap_state_change_from_drshift(skip);
            }
            return result;
        }

        // Token: 0x06000076 RID: 118 RVA: 0x00005724 File Offset: 0x00003924
        public void jtag_idle(int cycle)
        {
            if (this.cur_tap_state != 12)
            {
                this.target_tap_state = 12;
                this.tap_state_change(0);
                this.cur_tap_state = this.target_tap_state;
            }
            for (int i = 0; i < cycle; i++)
            {
                this.TCK_TMS_OUT(0, 1);
                this.TCK_TMS_OUT(1, 1);
                this.TCK_TMS_OUT(0, 0);
                this.TCK_TMS_OUT(1, 0);
                this.TCK_TMS_IN_IGNORE(0);
                this.TCK_TMS_IN_IGNORE(1);
            }
            if (this.cur_tap_state != this.return_tap_state)
            {
                this.target_tap_state = this.return_tap_state;
                this.tap_state_change(0);
                this.cur_tap_state = this.target_tap_state;
            }
        }

        // Token: 0x06000077 RID: 119 RVA: 0x000057C0 File Offset: 0x000039C0
        public void jtag_scan(bool ir_scan, byte type, byte[] out_buf, byte[] in_buf, int size)
        {
            if ((ir_scan && this.cur_tap_state != 10) || (!ir_scan && this.cur_tap_state != 2))
            {
                this.target_tap_state = (ir_scan ? 10 : 2);
                this.tap_state_change(0);
                this.cur_tap_state = this.target_tap_state;
            }
            ulong tmp = 0UL;
            for (int i = 0; i < size; i++)
            {
                byte tms = 0;
                if (i == size - 1)
                {
                    tms = 1;
                }
                byte tdi = 1;
                if (((int)out_buf[i / 8] & (1 << i % 8)) == 1 << i % 8 && type != 1)
                {
                    tdi = 0;
                    tmp |= 1UL << i;
                }
                this.TCK_TMS_OUT(0, tdi);
                this.TCK_TMS_OUT(1, tdi);
                this.TCK_TMS_OUT(0, tms);
                this.TCK_TMS_OUT(1, tms);
                if (type != 2)
                {
                    this.TCK_TMS_IN();
                }
                else
                {
                    this.TCK_TMS_IN_IGNORE(0);
                    this.TCK_TMS_IN_IGNORE(1);
                }
            }
            if (this.cur_tap_state != this.return_tap_state)
            {
                this.target_tap_state = this.return_tap_state;
                this.tap_state_change(1);
                this.cur_tap_state = this.target_tap_state;
            }
        }

        // Token: 0x06000078 RID: 120 RVA: 0x000058B8 File Offset: 0x00003AB8
        public void jtag_add_ir_scan(jtag.scanfield field)
        {
            int len = field.num_bits;
            bool ir_scan = true;
            byte type = field.type;
            this.jtag_scan(ir_scan, type, field.out_buf, null, len);
        }

        // Token: 0x06000079 RID: 121 RVA: 0x000058E8 File Offset: 0x00003AE8
        public void jtag_add_dr_scan(jtag.scanfield field)
        {
            int len = field.num_bits;
            bool ir_scan = false;
            byte type = field.type;
            this.jtag_scan(ir_scan, type, field.out_buf, null, len);
        }

        // Token: 0x0600007A RID: 122 RVA: 0x00005918 File Offset: 0x00003B18
        public void jtag_execute_queue()
        {
            uint noOfBytesTransferred = 0U;
            this.EmptyDeviceInputBuff();
            if (this.current_device == 0)
            {
                byte[] array = this.ftOutBuff;
                uint num = this.push_idx;
                this.push_idx = num + 1U;
                array[(int)num] = 135;
            }
            this.myFtdiDevice.Write(this.ftOutBuff, this.push_idx, ref noOfBytesTransferred);
            this.myFtdiDevice.Read(this.ftInBuff, this.pop_idx, ref noOfBytesTransferred);
        }

        // Token: 0x0600007B RID: 123 RVA: 0x00005988 File Offset: 0x00003B88
        public int riscv_read_idcode()
        {
            this.push_idx = 0U;
            this.pop_idx = 0U;
            this.return_tap_state = 12;
            jtag.scanfield ir_field = new jtag.scanfield();
            ir_field.num_bits = 5;
            ir_field.type = 2;
            ir_field.out_buf[0] = 1;
            this.jtag_add_ir_scan(ir_field);
            this.jtag_add_dr_scan(new jtag.scanfield
            {
                num_bits = 32,
                type = 1
            });
            this.jtag_execute_queue();
            int id_code = 0;
            int i = 0;
            while ((long)i < (long)((ulong)this.pop_idx))
            {
                if ((this.ftInBuff[i] & 1) == 0)
                {
                    id_code &= ~(1 << i);
                }
                else
                {
                    id_code |= 1 << i;
                }
                i++;
            }
            Console.WriteLine("RISCV ID CODE = " + id_code.ToString("X4"));
            return id_code;
        }

        // Token: 0x0600007C RID: 124 RVA: 0x00005A44 File Offset: 0x00003C44
        public int riscv_read_dtmcs()
        {
            this.push_idx = 0U;
            this.pop_idx = 0U;
            this.return_tap_state = 12;
            jtag.scanfield ir_field = new jtag.scanfield();
            ir_field.num_bits = 5;
            ir_field.type = 2;
            ir_field.out_buf[0] = 16;
            this.jtag_add_ir_scan(ir_field);
            this.jtag_add_dr_scan(new jtag.scanfield
            {
                num_bits = 32,
                type = 1
            });
            this.jtag_execute_queue();
            int dtmcs = 0;
            int i = 0;
            while ((long)i < (long)((ulong)this.pop_idx))
            {
                if ((this.ftInBuff[i] & 1) == 0)
                {
                    dtmcs &= ~(1 << i);
                }
                else
                {
                    dtmcs |= 1 << i;
                }
                i++;
            }
            Console.WriteLine("DTMCS = " + dtmcs.ToString("X4"));
            return dtmcs;
        }

        // Token: 0x0600007D RID: 125 RVA: 0x00005B00 File Offset: 0x00003D00
        public long riscv_read_dmi()
        {
            this.push_idx = 0U;
            this.pop_idx = 0U;
            this.return_tap_state = 12;
            jtag.scanfield ir_field = new jtag.scanfield();
            ir_field.num_bits = 5;
            ir_field.type = 2;
            ir_field.out_buf[0] = 17;
            this.jtag_add_ir_scan(ir_field);
            this.jtag_add_dr_scan(new jtag.scanfield
            {
                num_bits = 41,
                type = 1
            });
            this.jtag_execute_queue();
            long dmi = 0L;
            int i = 0;
            while ((long)i < (long)((ulong)this.pop_idx))
            {
                if ((this.ftInBuff[i] & 1) == 0)
                {
                    dmi &= ~(1L << (i & 31));
                }
                else
                {
                    dmi |= 1L << (i & 31);
                }
                i++;
            }
            Console.WriteLine("DMI = " + dmi.ToString("X8"));
            return dmi;
        }

        // Token: 0x0600007E RID: 126 RVA: 0x00005BBF File Offset: 0x00003DBF
        public void Sleep(int p)
        {
            Thread.Sleep(p);
        }

        // Token: 0x0600007F RID: 127 RVA: 0x00005BC8 File Offset: 0x00003DC8
        public bool CheckDevice()
        {
            uint count = 0U;
            this.ftStatus = this.myFtdiDevice.GetNumberOfDevices(ref count);
            return this.ftStatus == FTDI.FT_STATUS.FT_OK && count != 0U;
        }

        // Token: 0x06000080 RID: 128 RVA: 0x00005BF8 File Offset: 0x00003DF8
        public FTDI.FT_STATUS InitGPIO()
        {
            byte[] buffer = new byte[10];
            int i = 0;
            buffer[i++] = 128;
            buffer[i++] = 137;
            buffer[i++] = 251;
            uint noOfBytesTransferred = 0U;
            return this.myFtdiDevice.Write(buffer, i, ref noOfBytesTransferred);
        }

        // Token: 0x06000081 RID: 129 RVA: 0x00005C44 File Offset: 0x00003E44
        public bool InitialPort(out string infomation)
        {
            bool result = false;
            this.ftStatus = this.myFtdiDevice.GetNumberOfDevices(ref this.ftdiDeviceCount);
            if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
            {
                Console.WriteLine("Failed to get number of devices (error " + this.ftStatus.ToString() + ")");
                infomation = "Failed to get number of devices (error " + this.ftStatus.ToString() + ")";
                return result;
            }
            Console.WriteLine("Number of FTDI devices: " + this.ftdiDeviceCount.ToString());
            if (this.ftdiDeviceCount == 0U)
            {
                Console.WriteLine("Failed to get number of devices (error " + this.ftStatus.ToString() + ")");
                infomation = "Failed to get number of devices (error " + this.ftStatus.ToString() + ")";
                return result;
            }
            FTDI.FT_DEVICE_INFO_NODE[] ftdiDeviceList = new FTDI.FT_DEVICE_INFO_NODE[this.ftdiDeviceCount];
            this.ftStatus = this.myFtdiDevice.GetDeviceList(ftdiDeviceList);
            if (this.ftStatus == FTDI.FT_STATUS.FT_OK)
            {
                for (uint i = 0U; i < this.ftdiDeviceCount; i += 1U)
                {
                    Console.WriteLine("Device Index: " + i.ToString());
                    Console.WriteLine("Flags: " + string.Format("{0:x}", ftdiDeviceList[(int)i].Flags));
                    Console.WriteLine("Type: " + ftdiDeviceList[(int)i].Type.ToString());
                    Console.WriteLine("ID: " + string.Format("{0:x}", ftdiDeviceList[(int)i].ID));
                    Console.WriteLine("Location ID: " + string.Format("{0:x}", ftdiDeviceList[(int)i].LocId));
                    Console.WriteLine("Serial Number: " + ftdiDeviceList[(int)i].SerialNumber.ToString());
                    Console.WriteLine("Description: " + ftdiDeviceList[(int)i].Description.ToString());
                    Console.WriteLine("");
                }
            }
            if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
            {
                Console.WriteLine("Failed to open device (error " + this.ftStatus.ToString() + ")");
                infomation = "Failed to open devices (error " + this.ftStatus.ToString() + ")";
                return result;
            }
            int first_dev = 0;
            try
            {
                int j = 0;
                while ((long)j < (long)((ulong)this.ftdiDeviceCount))
                {
                    if (ftdiDeviceList[j].SerialNumber != null && ftdiDeviceList[j].SerialNumber.Length > 1)
                    {
                        Console.WriteLine(ftdiDeviceList[j].SerialNumber + ", " + ftdiDeviceList[j].SerialNumber[ftdiDeviceList[j].SerialNumber.Length - 1].ToString());
                        if (ftdiDeviceList[j].SerialNumber[ftdiDeviceList[j].SerialNumber.Length - 1] == 'A')
                        {
                            first_dev = j;
                            break;
                        }
                    }
                    j++;
                }
            }
            catch
            {
            }
            Console.WriteLine("open >" + ftdiDeviceList[first_dev].SerialNumber);
            this.ftStatus = this.myFtdiDevice.OpenBySerialNumber(ftdiDeviceList[first_dev].SerialNumber);
            if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
            {
                Console.WriteLine("Failed to open device (error " + this.ftStatus.ToString() + ")");
                infomation = "Failed to open devices (error " + this.ftStatus.ToString() + ")";
                return result;
            }
            result = true;
            infomation = "";
            if (ftdiDeviceList[first_dev].Type == FTDI.FT_DEVICE.FT_DEVICE_232R)
            {
                Console.WriteLine("FTD device is 232R");
            }
            else
            {
                if (ftdiDeviceList[first_dev].Type == FTDI.FT_DEVICE.FT_DEVICE_2232 || ftdiDeviceList[first_dev].Type == FTDI.FT_DEVICE.FT_DEVICE_4232H)
                {
                    this.current_device = 0;
                    if (ftdiDeviceList[first_dev].Type == FTDI.FT_DEVICE.FT_DEVICE_2232)
                    {
                        Console.WriteLine("FTD device is 2232");
                    }
                    else
                    {
                        Console.WriteLine("FTD device is 4232H");
                        this.current_device = 1;
                    }
                    this.ftStatus = this.myFtdiDevice.ResetDevice();
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device Reset NG!");
                        infomation += "FTD device Reset NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device Reset OK!");
                    }
                    this.ftStatus = this.myFtdiDevice.Purge(1U);
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device Purge NG!");
                        infomation += "FTD device Purge NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device Purge OK!");
                    }
                    this.ftStatus = this.myFtdiDevice.InTransferSize(65535U);
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device InTransferSize NG!");
                        infomation += "FTD device InTransferSize NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device InTransferSize OK!");
                    }
                    this.ftStatus = this.myFtdiDevice.SetCharacters(0, false, 0, false);
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device SetCharacters NG!");
                        infomation += "FTD device SetCharacters NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device SetCharacters OK!");
                    }
                    this.ftStatus = this.myFtdiDevice.SetTimeouts(500U, 500U);
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device SetTimeouts NG!");
                        infomation += "FTD device SetTimeouts NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device SetTimeouts OK!");
                    }
                    if (ftdiDeviceList[first_dev].Type == FTDI.FT_DEVICE.FT_DEVICE_2232)
                    {
                        this.ftStatus = this.myFtdiDevice.SetLatency(2);
                    }
                    else
                    {
                        this.ftStatus = this.myFtdiDevice.SetLatency(1);
                    }
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device SetLatency NG!");
                        infomation += "FTD device SetLatency NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device SetLatency OK!");
                    }
                    this.ftStatus = this.myFtdiDevice.SetBitMode(0, 0);
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device SetBitMode NG!");
                        infomation += "FTD device SetBitMode NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device SetBitMode OK!");
                    }
                    try
                    {
                        this.ftStatus = this.myFtdiDevice.SetBitMode(0, 2);
                    }
                    catch
                    {
                        Console.WriteLine("FTD device EnableMPSSE OK!");
                        return false;
                    }
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device EnableMPSSE NG!");
                        infomation += "FTD device EnableMPSSE NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device EnableMPSSE OK!");
                    }
                    byte[] inputbuff = new byte[10];
                    uint bufIdex = 0U;
                    inputbuff[0] = 132;
                    this.ftStatus = this.myFtdiDevice.Write(inputbuff, 1, ref bufIdex);
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device LoopBack NG!");
                        infomation += "FTD device LoopBack NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device LoopBack OK!");
                    }
                    this.ftStatus = this.SyncMPSSE();
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device SyncMPSSE NG!");
                        infomation += "FTD device SyncMPSSE NG!";
                    }
                    else
                    {
                        Console.WriteLine("FTD device SyncMPSSE OK!");
                    }
                    this.Sleep(50);
                    this.ftStatus = this.SetClock(this.JtagFreq);
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device SetClock NG!");
                        infomation += "FTD device SetClock NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device SetClock OK!");
                    }
                    this.Sleep(20);
                    bufIdex = 0U;
                    inputbuff[0] = 133;
                    this.ftStatus = this.myFtdiDevice.Write(inputbuff, 1, ref bufIdex);
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device OFF LoopBack NG!");
                        infomation += "FTD device OFF LoopBack NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device OFF LoopBack OK!");
                    }
                    this.ftStatus = this.EmptyDeviceInputBuff();
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device EmptyDeviceInputBuff NG!");
                        infomation += "FTD device EmptyDeviceInputBuff NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device EmptyDeviceInputBuff OK!");
                    }
                    this.ftStatus = this.SetGPIOLow(19, 19);
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device SetGPIOLow NG!");
                        infomation += "FTD device SetGPIOLow NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device SetGPIOLow OK!");
                    }
                    this.ftStatus = this.InitGPIO();
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device InitGPIO NG!");
                        infomation += "FTD device InitGPIO NG!";
                        result = false;
                    }
                    else
                    {
                        Console.WriteLine("FTD device InitGPIO OK!");
                    }
                    bufIdex = 0U;
                    inputbuff[0] = 140;
                    this.ftStatus = this.myFtdiDevice.Write(inputbuff, 1, ref bufIdex);
                    if (this.ftStatus != FTDI.FT_STATUS.FT_OK)
                    {
                        Console.WriteLine("FTD device 3Phase CLK NG!");
                        infomation += "FTD device 3Phase NG!";
                        return false;
                    }
                    Console.WriteLine("FTD device 3Phase CLK OK!");
                    return result;
                }
                if (ftdiDeviceList[first_dev].Type == FTDI.FT_DEVICE.FT_DEVICE_BM)
                {
                    Console.WriteLine("FTD device is BM");
                    result = false;
                }
            }
            return result;
        }

        // Token: 0x0400005A RID: 90
        public FTDI myFtdiDevice;

        // Token: 0x0400005B RID: 91
        public uint ftdiDeviceCount;

        // Token: 0x0400005C RID: 92
        public FTDI.FT_STATUS ftStatus;

        // Token: 0x0400005D RID: 93
        public byte[] ftOutBuff = new byte[65535];

        // Token: 0x0400005E RID: 94
        public byte[] ftInBuff = new byte[65535];

        // Token: 0x0400005F RID: 95
        public uint pop_idx;

        // Token: 0x04000060 RID: 96
        public uint push_idx;

        // Token: 0x04000061 RID: 97
        public uint JtagFreq;

        // Token: 0x04000062 RID: 98
        public const uint MID_COMMENTED_AFTER_REVIEW_COMMENT = 0U;

        // Token: 0x04000063 RID: 99
        public const uint MID_COMMENTED_AFTER_REVIEW_COMMENT_ENTRY_EXIT = 0U;

        // Token: 0x04000064 RID: 100
        public const uint MID_NO_CHANNEL_FOUND = 0U;

        // Token: 0x04000065 RID: 101
        public const uint MID_NO_MPSSE = 0U;

        // Token: 0x04000066 RID: 102
        public const uint MID_MPSSE_AVAILABLE = 1U;

        // Token: 0x04000067 RID: 103
        public const uint MID_MAX_IN_BUF_SIZE = 4096U;

        // Token: 0x04000068 RID: 104
        public const uint MID_ECHO_COMMAND_ONCE = 0U;

        // Token: 0x04000069 RID: 105
        public const uint MID_ECHO_COMMAND_CONTINUOUSLY = 1U;

        // Token: 0x0400006A RID: 106
        public const byte MID_ECHO_CMD_1 = 170;

        // Token: 0x0400006B RID: 107
        public const byte MID_ECHO_CMD_2 = 171;

        // Token: 0x0400006C RID: 108
        public const byte MID_BAD_COMMAND_RESPONSE = 250;

        // Token: 0x0400006D RID: 109
        public const uint MID_CMD_NOT_ECHOED = 0U;

        // Token: 0x0400006E RID: 110
        public const uint MID_CMD_ECHOED = 1U;

        // Token: 0x0400006F RID: 111
        public const byte MID_SET_LOW_BYTE_DATA_BITS_CMD = 128;

        // Token: 0x04000070 RID: 112
        public const byte MID_GET_LOW_BYTE_DATA_BITS_CMD = 129;

        // Token: 0x04000071 RID: 113
        public const byte MID_SET_HIGH_BYTE_DATA_BITS_CMD = 130;

        // Token: 0x04000072 RID: 114
        public const byte MID_GET_HIGH_BYTE_DATA_BITS_CMD = 131;

        // Token: 0x04000073 RID: 115
        public const byte MID_SET_CLOCK_FREQUENCY_CMD = 134;

        // Token: 0x04000074 RID: 116
        public const byte MID_SET_LOW_BYTE_DATA_BITS_DATA = 19;

        // Token: 0x04000075 RID: 117
        public const byte MID_SET_HIGH_BYTE_DATA_BITS_DATA = 15;

        // Token: 0x04000076 RID: 118
        public const uint MID_6MHZ = 6000000U;

        // Token: 0x04000077 RID: 119
        public const uint MID_30MHZ = 12000000U;

        // Token: 0x04000078 RID: 120
        public const uint DISABLE_CLOCK_DIVIDE = 138U;

        // Token: 0x04000079 RID: 121
        public const uint ENABLE_CLOCK_DIVIDE = 139U;

        // Token: 0x0400007A RID: 122
        public const uint MID_LOOPBACK_FALSE = 0U;

        // Token: 0x0400007B RID: 123
        public const uint MID_LOOPBACK_TRUE = 1U;

        // Token: 0x0400007C RID: 124
        public const byte MID_TURN_ON_LOOPBACK_CMD = 132;

        // Token: 0x0400007D RID: 125
        public const byte MID_TURN_OFF_LOOPBACK_CMD = 133;

        // Token: 0x0400007E RID: 126
        public const uint MID_LEN_MAX_ERROR_STRING = 500U;

        // Token: 0x0400007F RID: 127
        public const byte START_DURATION_1 = 4;

        // Token: 0x04000080 RID: 128
        public const byte START_DURATION_2 = 8;

        // Token: 0x04000081 RID: 129
        public const byte STOP_DURATION_1 = 4;

        // Token: 0x04000082 RID: 130
        public const byte STOP_DURATION_2 = 4;

        // Token: 0x04000083 RID: 131
        public const byte STOP_DURATION_3 = 4;

        // Token: 0x04000084 RID: 132
        public const byte SEND_ACK = 0;

        // Token: 0x04000085 RID: 133
        public const byte SEND_NACK = 128;

        // Token: 0x04000086 RID: 134
        public const byte I2C_ADDRESS_READ_MASK = 1;

        // Token: 0x04000087 RID: 135
        public const byte I2C_ADDRESS_WRITE_MASK = 254;

        // Token: 0x04000088 RID: 136
        public const uint MIN_CLOCK_RATE = 0U;

        // Token: 0x04000089 RID: 137
        public const uint MAX_CLOCK_RATE = 30000000U;

        // Token: 0x0400008A RID: 138
        public const uint MIN_LATENCY_TIMER = 0U;

        // Token: 0x0400008B RID: 139
        public const uint MAX_LATENCY_TIMER = 255U;

        // Token: 0x0400008C RID: 140
        public const uint USB_INPUT_BUFFER_SIZE = 65536U;

        // Token: 0x0400008D RID: 141
        public const uint USB_OUTPUT_BUFFER_SIZE = 65536U;

        // Token: 0x0400008E RID: 142
        public const uint DISABLE_EVENT = 0U;

        // Token: 0x0400008F RID: 143
        public const uint DISABLE_CHAR = 0U;

        // Token: 0x04000090 RID: 144
        public const uint DEVICE_READ_TIMEOUT_INFINITE = 0U;

        // Token: 0x04000091 RID: 145
        public const uint DEVICE_WRITE_TIMEOUT = 5000U;

        // Token: 0x04000092 RID: 146
        public const uint INTERFACE_MASK_IN = 0U;

        // Token: 0x04000093 RID: 147
        public const uint INTERFACE_MASK_OUT = 1U;

        // Token: 0x04000094 RID: 148
        public const uint RESET_INTERFACE = 0U;

        // Token: 0x04000095 RID: 149
        public const uint ENABLE_MPSSE = 2U;

        // Token: 0x04000096 RID: 150
        public const byte MPSSE_CMD_SET_DATA_BITS_LOWBYTE = 128;

        // Token: 0x04000097 RID: 151
        public const byte MPSSE_CMD_SET_DATA_BITS_HIGHBYTE = 130;

        // Token: 0x04000098 RID: 152
        public const byte MPSSE_CMD_GET_DATA_BITS_LOWBYTE = 129;

        // Token: 0x04000099 RID: 153
        public const byte MPSSE_CMD_GET_DATA_BITS_HIGHBYTE = 131;

        // Token: 0x0400009A RID: 154
        public const byte MPSSE_CMD_SEND_IMMEDIATE = 135;

        // Token: 0x0400009B RID: 155
        public const byte MPSSE_CMD_ENABLE_3PHASE_CLOCKING = 140;

        // Token: 0x0400009C RID: 156
        public const byte MPSSE_CMD_DISABLE_3PHASE_CLOCKING = 141;

        // Token: 0x0400009D RID: 157
        public const byte MPSSE_CMD_ENABLE_DRIVE_ONLY_ZERO = 158;

        // Token: 0x0400009E RID: 158
        public const byte MPSSE_CMD_DATA_OUT_BITS_POS_EDGE = 18;

        // Token: 0x0400009F RID: 159
        public const byte MPSSE_CMD_DATA_OUT_BITS_NEG_EDGE = 19;

        // Token: 0x040000A0 RID: 160
        public const byte MPSSE_CMD_DATA_IN_BITS_POS_EDGE = 34;

        // Token: 0x040000A1 RID: 161
        public const byte MPSSE_CMD_DATA_IN_BITS_NEG_EDGE = 38;

        // Token: 0x040000A2 RID: 162
        public const byte MPSSE_CMD_DATA_BITS_IN_POS_OUT_NEG_EDGE = 51;

        // Token: 0x040000A3 RID: 163
        public const byte MPSSE_CMD_DATA_BITS_IN_NEG_OUT_POS_EDGE = 54;

        // Token: 0x040000A4 RID: 164
        public const byte MPSSE_CMD_DATA_OUT_BYTES_POS_EDGE = 16;

        // Token: 0x040000A5 RID: 165
        public const byte MPSSE_CMD_DATA_OUT_BYTES_NEG_EDGE = 17;

        // Token: 0x040000A6 RID: 166
        public const byte MPSSE_CMD_DATA_IN_BYTES_POS_EDGE = 32;

        // Token: 0x040000A7 RID: 167
        public const byte MPSSE_CMD_DATA_IN_BYTES_NEG_EDGE = 36;

        // Token: 0x040000A8 RID: 168
        public const byte MPSSE_CMD_DATA_BYTES_IN_POS_OUT_NEG_EDGE = 49;

        // Token: 0x040000A9 RID: 169
        public const byte MPSSE_CMD_DATA_BYTES_IN_NEG_OUT_POS_EDGE = 52;

        // Token: 0x040000AA RID: 170
        public const byte DIRECTION_TCKOUT_TMSIN = 81;

        // Token: 0x040000AB RID: 171
        public const byte DIRECTION_TCKOUT_TMSOUT = 83;

        // Token: 0x040000AC RID: 172
        public const byte VALUE_TCKLOW_TMSLOW = 0;

        // Token: 0x040000AD RID: 173
        public const byte VALUE_TCKHIGH_TMSLOW = 1;

        // Token: 0x040000AE RID: 174
        public const byte VALUE_TCKLOW_TMSHIGH = 2;

        // Token: 0x040000AF RID: 175
        public const byte VALUE_TCKHIGH_TMSHIGH = 3;

        // Token: 0x040000B0 RID: 176
        public const byte DATA_SIZE_8BITS = 7;

        // Token: 0x040000B1 RID: 177
        public const byte DATA_SIZE_1BIT = 0;

        // Token: 0x040000B2 RID: 178
        public const ushort I2C_ENABLE_DRIVE_ONLY_ZERO = 2;

        // Token: 0x040000B3 RID: 179
        public const byte TAP_RESET = 15;

        // Token: 0x040000B4 RID: 180
        public const byte TAP_IRCAPTURE = 14;

        // Token: 0x040000B5 RID: 181
        public const byte TAP_IRUPDATE = 13;

        // Token: 0x040000B6 RID: 182
        public const byte TAP_IDLE = 12;

        // Token: 0x040000B7 RID: 183
        public const byte TAP_IRPAUSE = 11;

        // Token: 0x040000B8 RID: 184
        public const byte TAP_IRSHIFT = 10;

        // Token: 0x040000B9 RID: 185
        public const byte TAP_IREXIT1 = 9;

        // Token: 0x040000BA RID: 186
        public const byte TAP_IREXIT2 = 8;

        // Token: 0x040000BB RID: 187
        public const byte TAP_DRSELECT = 7;

        // Token: 0x040000BC RID: 188
        public const byte TAP_DRCAPTRUE = 6;

        // Token: 0x040000BD RID: 189
        public const byte TAP_DRUPDATE = 5;

        // Token: 0x040000BE RID: 190
        public const byte TAP_IRSELECT = 4;

        // Token: 0x040000BF RID: 191
        public const byte TAP_DRPAUSE = 3;

        // Token: 0x040000C0 RID: 192
        public const byte TAP_DRSHIFT = 2;

        // Token: 0x040000C1 RID: 193
        public const byte TAP_DREXIT1 = 1;

        // Token: 0x040000C2 RID: 194
        public const byte TAP_DREXIT2 = 0;

        // Token: 0x040000C3 RID: 195
        public const byte TAP_INVALID = 255;

        // Token: 0x040000C4 RID: 196
        public byte cur_tap_state;

        // Token: 0x040000C5 RID: 197
        public byte target_tap_state;

        // Token: 0x040000C6 RID: 198
        public byte return_tap_state;

        // Token: 0x040000C7 RID: 199
        private byte[] seq_1 = new byte[] { 7, 1, 1, 1, 1, 1, 1, 1 };

        // Token: 0x040000C8 RID: 200
        private byte[] seq_2;

        // Token: 0x040000C9 RID: 201
        private byte[] seq_3;

        // Token: 0x040000CA RID: 202
        private byte[] seq_4;

        // Token: 0x040000CB RID: 203
        private byte[] seq_5;

        // Token: 0x040000CC RID: 204
        private byte[] seq_6;

        // Token: 0x040000CD RID: 205
        private byte[] seq_7;

        // Token: 0x040000CE RID: 206
        private byte[] seq_8;

        // Token: 0x040000CF RID: 207
        private byte[] seq_9;

        // Token: 0x040000D0 RID: 208
        private byte[] seq_10;

        // Token: 0x040000D1 RID: 209
        private byte[] seq_11;

        // Token: 0x040000D2 RID: 210
        private byte[] seq_12;

        // Token: 0x040000D3 RID: 211
        private byte[] seq_13;

        // Token: 0x040000D4 RID: 212
        private byte[] seq_14;

        // Token: 0x040000D5 RID: 213
        private byte[] seq_15;

        // Token: 0x040000D6 RID: 214
        private byte[] seq_16;

        // Token: 0x040000D7 RID: 215
        private byte[] seq_17;

        // Token: 0x040000D8 RID: 216
        public const byte SCAN_IN = 1;

        // Token: 0x040000D9 RID: 217
        public const byte SCAN_OUT = 2;

        // Token: 0x040000DA RID: 218
        public int current_device;

        // Token: 0x02000018 RID: 24
        public class scanfield
        {
            // Token: 0x06000183 RID: 387 RVA: 0x00013128 File Offset: 0x00011328
            public scanfield()
            {
                for (int i = 0; i < 128; i++)
                {
                    this.out_buf[i] = 0;
                }
            }

            // Token: 0x040001CE RID: 462
            public int num_bits;

            // Token: 0x040001CF RID: 463
            public byte type;

            // Token: 0x040001D0 RID: 464
            public byte[] out_buf = new byte[128];
        }
    }
}
