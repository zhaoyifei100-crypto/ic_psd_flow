using System;
using System.Threading;

namespace G_Writer
{
    // Token: 0x0200000A RID: 10
    public class riscv
    {
        // Token: 0x060000BB RID: 187 RVA: 0x0000B540 File Offset: 0x00009740
        public void flash_config(flash setting)
        {
            uint size;
            if (this.FLASH_ID == 1261768U || this.FLASH_ID == 1269893U || this.FLASH_ID == 1258078U || this.FLASH_ID == 1269854U || this.FLASH_ID == 1261600U || this.FLASH_ID == 1269939U)
            {
                size = 524288U;
            }
            else
            {
                size = setting.flash_size;
            }
            this.program_buff = new byte[size];
            this.flash_hex = new byte[size];
            int i = 0;
            while ((long)i < (long)((ulong)size))
            {
                this.flash_hex[i] = byte.MaxValue;
                this.program_buff[i] = byte.MaxValue;
                i++;
            }
            this.flash_cfg = setting;
        }

        // Token: 0x060000BC RID: 188 RVA: 0x0000B5F4 File Offset: 0x000097F4
        public riscv(uint clk)
        {
            this.gsv_bus = new jtag(clk);
            if (this.gsv_bus == null || !this.gsv_bus.myFtdiDevice.IsOpen)
            {
                this.gsv_bus = new jtag(clk);
                string rt;
                if (!this.gsv_bus.InitialPort(out rt))
                {
                    this.gsv_bus.myFtdiDevice.Close();
                    this.info = "fail to close JTAG device";
                }
                else
                {
                    this.info = "success to open JTAG device";
                    if (this.gsv_bus.current_device == 0)
                    {
                        this.batch_size = 12;
                    }
                    else
                    {
                        this.batch_size = 24;
                    }
                }
                this.gsv_bus.return_tap_state = 12;
                this.dm.dmi_busy_delay = 7;
                this.dm.abits = 7;
                this.dm.support_increment = true;
                this.dm.progbuf_cache = new uint[32];
                for (int i = 0; i < 32; i++)
                {
                    this.dm.progbuf_cache[i] = 0U;
                }
            }
        }

        // Token: 0x060000BD RID: 189 RVA: 0x0000B768 File Offset: 0x00009968
        ~riscv()
        {
            if (this.gsv_bus != null && this.gsv_bus.myFtdiDevice.IsOpen)
            {
                this.gsv_bus.myFtdiDevice.Close();
                this.gsv_bus = null;
            }
        }

        // Token: 0x060000BE RID: 190 RVA: 0x0000B7C0 File Offset: 0x000099C0
        public void select_dmi()
        {
            jtag.scanfield ir_field = new jtag.scanfield();
            ir_field.num_bits = 5;
            ir_field.type = 2;
            ir_field.out_buf[0] = 17;
            this.gsv_bus.jtag_add_ir_scan(ir_field);
        }

        // Token: 0x060000BF RID: 191 RVA: 0x0000B7F8 File Offset: 0x000099F8
        public uint dtmcontrol_scan(uint send)
        {
            this.gsv_bus.push_idx = 0U;
            this.gsv_bus.pop_idx = 0U;
            this.gsv_bus.return_tap_state = 12;
            jtag.scanfield ir_field = new jtag.scanfield();
            ir_field.num_bits = 5;
            ir_field.type = 2;
            ir_field.out_buf[0] = 16;
            this.gsv_bus.jtag_add_ir_scan(ir_field);
            jtag.scanfield dr_field = new jtag.scanfield();
            dr_field.num_bits = 32;
            dr_field.type = 3;
            dr_field.out_buf[0] = (byte)send;
            dr_field.out_buf[1] = (byte)(send >> 8);
            dr_field.out_buf[2] = (byte)(send >> 16);
            dr_field.out_buf[3] = (byte)(send >> 24);
            this.gsv_bus.jtag_add_dr_scan(dr_field);
            this.select_dmi();
            this.gsv_bus.jtag_execute_queue();
            uint dtmcs = 0U;
            int i = 0;
            while ((long)i < (long)((ulong)this.gsv_bus.pop_idx))
            {
                if ((this.gsv_bus.ftInBuff[i] & 1) == 0)
                {
                    dtmcs &= ~(1U << i);
                }
                else
                {
                    dtmcs |= 1U << i;
                }
                i++;
            }
            Console.WriteLine("DTMCS: " + dtmcs.ToString("X") + " to " + send.ToString("X4"));
            return dtmcs;
        }

        // Token: 0x060000C0 RID: 192 RVA: 0x0000B924 File Offset: 0x00009B24
        public void increase_dmi_busy_delay()
        {
            Console.WriteLine("increase dmi busy " + this.dm.dmi_busy_delay.ToString());
            this.dm.dmi_busy_delay = this.dm.dmi_busy_delay + (this.dm.dmi_busy_delay / 10 + 1);
            this.dtmcontrol_scan(65536U);
        }

        // Token: 0x060000C1 RID: 193 RVA: 0x0000B97C File Offset: 0x00009B7C
        public riscv.DMI_STATUS dmi_scan(ref uint addr_in, ref uint data_in, riscv.DMI_OPS op, uint addr_out, uint data_out, bool exec)
        {
            this.gsv_bus.push_idx = 0U;
            this.gsv_bus.pop_idx = 0U;
            this.gsv_bus.return_tap_state = 12;
            jtag.scanfield dr_field = new jtag.scanfield();
            dr_field.num_bits = this.dm.abits + 2 + 32;
            int cnt = (dr_field.num_bits + 7) / 8;
            dr_field.type = 3;
            ulong tmp = ((ulong)data_out << 2) | (ulong)((long)op) | ((ulong)addr_out << 34);
            for (int i = 0; i < cnt; i++)
            {
                dr_field.out_buf[i] = (byte)(tmp >> i * 8);
            }
            this.gsv_bus.jtag_add_dr_scan(dr_field);
            if (this.dm.dmi_busy_delay != 0)
            {
                this.gsv_bus.jtag_idle(this.dm.dmi_busy_delay);
            }
            if (exec)
            {
                this.gsv_bus.jtag_idle(this.EXECUTE_DELAY);
            }
            this.gsv_bus.jtag_execute_queue();
            ulong result = 0UL;
            int j = 0;
            while ((long)j < (long)((ulong)this.gsv_bus.pop_idx))
            {
                if ((this.gsv_bus.ftInBuff[j] & 1) == 0)
                {
                    result &= ~(1UL << j);
                }
                else
                {
                    result |= 1UL << j;
                }
                j++;
            }
            riscv.DMI_STATUS dmi_STATUS = (riscv.DMI_STATUS)(result & 3UL);
            data_in = (uint)(result >> 2);
            addr_in = (uint)(result >> 34);
            int num = this.start_debug;
            return dmi_STATUS;
        }

        // Token: 0x060000C2 RID: 194 RVA: 0x0000BAC4 File Offset: 0x00009CC4
        public void dmi_add_batch_write(uint addr, uint value)
        {
            jtag.scanfield dr_field = new jtag.scanfield();
            dr_field.num_bits = this.dm.abits + 2 + 32;
            int cnt = (dr_field.num_bits + 7) / 8;
            dr_field.type = 2;
            ulong tmp = ((ulong)value << 2) | 2UL | ((ulong)addr << 34);
            for (int i = 0; i < cnt; i++)
            {
                dr_field.out_buf[i] = (byte)(tmp >> i * 8);
            }
            this.gsv_bus.jtag_add_dr_scan(dr_field);
            if (this.dm.dmi_busy_delay != 0)
            {
                this.gsv_bus.jtag_idle(this.dm.dmi_busy_delay);
            }
            if (this.EXECUTE_DELAY > 0)
            {
                this.gsv_bus.jtag_idle(this.EXECUTE_DELAY);
            }
            dr_field = new jtag.scanfield();
            dr_field.num_bits = this.dm.abits + 2 + 32;
            cnt = (dr_field.num_bits + 7) / 8;
            dr_field.type = 3;
            tmp = 0UL | ((ulong)addr << 34);
            for (int j = 0; j < cnt; j++)
            {
                dr_field.out_buf[j] = (byte)(tmp >> j * 8);
            }
            this.gsv_bus.jtag_add_dr_scan(dr_field);
            if (this.dm.dmi_busy_delay != 0)
            {
                this.gsv_bus.jtag_idle(this.dm.dmi_busy_delay);
            }
            if (this.EXECUTE_DELAY > 0)
            {
                this.gsv_bus.jtag_idle(this.EXECUTE_DELAY);
            }
        }

        // Token: 0x060000C3 RID: 195 RVA: 0x0000BC18 File Offset: 0x00009E18
        public void dmi_add_batch_read(uint addr)
        {
            jtag.scanfield dr_field = new jtag.scanfield();
            dr_field.num_bits = this.dm.abits + 2 + 32;
            int cnt = (dr_field.num_bits + 7) / 8;
            dr_field.type = 2;
            ulong tmp = 1UL | ((ulong)addr << 34);
            for (int i = 0; i < cnt; i++)
            {
                dr_field.out_buf[i] = (byte)(tmp >> i * 8);
            }
            this.gsv_bus.jtag_add_dr_scan(dr_field);
            if (this.dm.dmi_busy_delay != 0)
            {
                this.gsv_bus.jtag_idle(this.dm.dmi_busy_delay);
            }
            if (this.EXECUTE_DELAY > 0)
            {
                this.gsv_bus.jtag_idle(this.EXECUTE_DELAY);
            }
            dr_field = new jtag.scanfield();
            dr_field.num_bits = this.dm.abits + 2 + 32;
            cnt = (dr_field.num_bits + 7) / 8;
            dr_field.type = 3;
            tmp = 0UL | ((ulong)addr << 34);
            for (int j = 0; j < cnt; j++)
            {
                dr_field.out_buf[j] = (byte)(tmp >> j * 8);
            }
            this.gsv_bus.jtag_add_dr_scan(dr_field);
            if (this.dm.dmi_busy_delay != 0)
            {
                this.gsv_bus.jtag_idle(this.dm.dmi_busy_delay);
            }
            if (this.EXECUTE_DELAY > 0)
            {
                this.gsv_bus.jtag_idle(this.EXECUTE_DELAY);
            }
        }

        // Token: 0x060000C4 RID: 196 RVA: 0x0000BD68 File Offset: 0x00009F68
        public int dmi_opration(ref uint data_in, riscv.DMI_OPS op, uint addr, uint data_out, int timeout_sec, bool exec, bool ensure_sucess)
        {
            this.select_dmi();
            uint addr_in = 0U;
            int start = Environment.TickCount;
            riscv.DMI_STATUS status;
            for (;;)
            {
                status = this.dmi_scan(ref addr_in, ref data_in, op, addr, data_out, exec);
                if (status != riscv.DMI_STATUS.DMI_ST_BUSY)
                {
                    break;
                }
                this.increase_dmi_busy_delay();
                if (Math.Abs(Environment.TickCount - start) > timeout_sec)
                {
                    goto Block_3;
                }
            }
            if (status != riscv.DMI_STATUS.DMI_ST_SUCCESS)
            {
                Console.WriteLine(string.Concat(new string[]
                {
                    "fail dmi status ",
                    status.ToString(),
                    " operation: ",
                    op.ToString(),
                    ", ",
                    addr.ToString("X4")
                }));
                return -1;
            }
            start = Environment.TickCount;
            if (ensure_sucess)
            {
                for (;;)
                {
                    status = this.dmi_scan(ref addr_in, ref data_in, riscv.DMI_OPS.DMI_OP_NOP, addr, 0U, false);
                    if (status != riscv.DMI_STATUS.DMI_ST_BUSY)
                    {
                        break;
                    }
                    this.increase_dmi_busy_delay();
                    if (Math.Abs(Environment.TickCount - start) > timeout_sec)
                    {
                        goto Block_6;
                    }
                }
                if (status != riscv.DMI_STATUS.DMI_ST_SUCCESS)
                {
                    Console.WriteLine(string.Concat(new string[]
                    {
                        "fail dmi status ",
                        status.ToString(),
                        " operation: (NOP), ",
                        addr.ToString("X4"),
                        ", ",
                        data_in.ToString("X4")
                    }));
                    return -1;
                }
                return 0;
                Block_6:
                Console.WriteLine("fail timeout(BUSY)  operation: (NOP), " + addr.ToString("X4"));
                return -2;
            }
            return 0;
            Block_3:
            Console.WriteLine("fail timeout(BUSY)  operation: " + op.ToString() + ", " + addr.ToString("X4"));
            return -2;
        }

        // Token: 0x060000C5 RID: 197 RVA: 0x0000BEF7 File Offset: 0x0000A0F7
        public int dmi_read(uint address, ref uint value)
        {
            return this.dmi_opration(ref value, riscv.DMI_OPS.DMI_OP_READ, address, 0U, this.CMD_TIMEOUT, false, true);
        }

        // Token: 0x060000C6 RID: 198 RVA: 0x0000BF0B File Offset: 0x0000A10B
        public int dmi_read_exec(uint address, ref uint value)
        {
            return this.dmi_opration(ref value, riscv.DMI_OPS.DMI_OP_READ, address, 0U, this.CMD_TIMEOUT, true, true);
        }

        // Token: 0x060000C7 RID: 199 RVA: 0x0000BF20 File Offset: 0x0000A120
        public int dmi_write(uint address, uint value)
        {
            uint data_in = 0U;
            return this.dmi_opration(ref data_in, riscv.DMI_OPS.DMI_OP_WRITE, address, value, this.CMD_TIMEOUT, false, true);
        }

        // Token: 0x060000C8 RID: 200 RVA: 0x0000BF44 File Offset: 0x0000A144
        public int dmi_write_exec(uint address, uint value, bool entrue)
        {
            uint data_in = 0U;
            return this.dmi_opration(ref data_in, riscv.DMI_OPS.DMI_OP_WRITE, address, value, this.CMD_TIMEOUT, true, entrue);
        }

        // Token: 0x060000C9 RID: 201 RVA: 0x0000BF66 File Offset: 0x0000A166
        public int dmstatus_read(ref uint dmstatus, bool authenticated)
        {
            return this.dmi_opration(ref dmstatus, riscv.DMI_OPS.DMI_OP_READ, 17U, 0U, this.CMD_TIMEOUT, false, true);
        }

        // Token: 0x060000CA RID: 202 RVA: 0x0000BF7C File Offset: 0x0000A17C
        public int dmcontrol_reset()
        {
            uint dmstatus = 0U;
            this.dmi_opration(ref dmstatus, riscv.DMI_OPS.DMI_OP_WRITE, 16U, 0U, this.CMD_TIMEOUT, false, true);
            this.dmi_opration(ref dmstatus, riscv.DMI_OPS.DMI_OP_WRITE, 16U, 1U, this.CMD_TIMEOUT, false, true);
            return 0;
        }

        // Token: 0x060000CB RID: 203 RVA: 0x0000BFB8 File Offset: 0x0000A1B8
        public int dmregisters_check()
        {
            uint dmstatus = 0U;
            this.dmi_opration(ref dmstatus, riscv.DMI_OPS.DMI_OP_READ, 16U, 0U, this.CMD_TIMEOUT, false, true);
            this.dmi_opration(ref dmstatus, riscv.DMI_OPS.DMI_OP_READ, 17U, 0U, this.CMD_TIMEOUT, false, true);
            this.dmi_opration(ref dmstatus, riscv.DMI_OPS.DMI_OP_READ, 18U, 0U, this.CMD_TIMEOUT, false, true);
            return 0;
        }

        // Token: 0x060000CC RID: 204 RVA: 0x0000C008 File Offset: 0x0000A208
        public int wait_for_idle(ref uint abstractcs)
        {
            int start = Environment.TickCount;
            while (this.dmi_read(22U, ref abstractcs) >= 0)
            {
                if ((abstractcs & 4096U) == 0U)
                {
                    return 0;
                }
                if (Math.Abs(Environment.TickCount - start) > this.CMD_TIMEOUT)
                {
                    uint error = (abstractcs & 1792U) >> 8;
                    string[] errors = new string[] { "none", "busy", "not support", "exception", "halt/resume", "reserved", "reserved", "other" };
                    Console.WriteLine("Abstract command ended in error " + errors[(int)error] + "abstractcs = 0x" + abstractcs.ToString("X4"));
                    return -2;
                }
            }
            return -1;
        }

        // Token: 0x060000CD RID: 205 RVA: 0x0000C0C0 File Offset: 0x0000A2C0
        public int execute_abstract_command(uint command)
        {
            if (this.dmi_write_exec(23U, command, false) < 0)
            {
                return -1;
            }
            uint abstractcs = 0U;
            int result = this.wait_for_idle(ref abstractcs);
            uint error = (abstractcs & 1792U) >> 8;
            if (error != 0U || result < 0)
            {
                this.dmi_write(22U, 1792U);
                Console.WriteLine("execute_abstract_command fail err = " + error.ToString() + ", result = " + result.ToString());
                return -2;
            }
            return 0;
        }

        // Token: 0x060000CE RID: 206 RVA: 0x0000C12C File Offset: 0x0000A32C
        public uint read_adstract_arg(int index, int size_bits)
        {
            uint value = 0U;
            uint offset = (uint)(index * size_bits / 32);
            this.dmi_read(4U + offset, ref value);
            return value;
        }

        // Token: 0x060000CF RID: 207 RVA: 0x0000C150 File Offset: 0x0000A350
        public int write_abstract_arg(int index, int size_bits, uint value)
        {
            uint offset = (uint)(index * size_bits / 32);
            this.dmi_write(4U + offset, value);
            return 0;
        }

        // Token: 0x060000D0 RID: 208 RVA: 0x0000C170 File Offset: 0x0000A370
        public int register_read_abstract(uint offset, ref uint value)
        {
            uint cmd = 0U;
            cmd |= 2097152U;
            cmd |= 131072U;
            cmd |= offset & 65535U;
            int result = this.execute_abstract_command(cmd);
            if (cmd < 0U)
            {
                Console.WriteLine("access register " + offset.ToString("X") + " read fail !!!");
                return result;
            }
            value = this.read_adstract_arg(0, 32);
            return 0;
        }

        // Token: 0x060000D1 RID: 209 RVA: 0x0000C1D4 File Offset: 0x0000A3D4
        public int register_write_abstract(uint offset, uint value)
        {
            uint cmd = 0U;
            cmd |= 2097152U;
            cmd |= 196608U;
            cmd |= offset & 65535U;
            if (this.write_abstract_arg(0, 32, value) < 0)
            {
                return -1;
            }
            int result = this.execute_abstract_command(cmd);
            if (cmd < 0U)
            {
                Console.WriteLine("access register " + offset.ToString("X") + " write fail !!!");
                return result;
            }
            return 0;
        }

        // Token: 0x060000D2 RID: 210 RVA: 0x0000C23C File Offset: 0x0000A43C
        public uint set_hartsel(uint init, uint index)
        {
            init &= 4227923967U;
            init &= 4294901823U;
            uint index_lo = index & 1023U;
            init |= index_lo << 16;
            uint index_hi = index >> 10;
            init |= index_hi << 6;
            return init;
        }

        // Token: 0x060000D3 RID: 211 RVA: 0x0000C278 File Offset: 0x0000A478
        public int riscv_select_current_hart()
        {
            uint dmcontrol = 0U;
            if (this.dmi_read(16U, ref dmcontrol) < 0)
            {
                return -1;
            }
            dmcontrol = this.set_hartsel(dmcontrol, 0U);
            return this.dmi_write(16U, dmcontrol);
        }

        // Token: 0x060000D4 RID: 212 RVA: 0x0000C2A8 File Offset: 0x0000A4A8
        public uint access_memory_command(uint size, bool bvirtual, bool postincrement, bool write)
        {
            uint command = 33554432U;
            if (bvirtual)
            {
                command |= 8388608U;
            }
            command |= size << 20;
            if (postincrement)
            {
                command |= 524288U;
            }
            if (write)
            {
                command |= 65536U;
            }
            return command;
        }

        // Token: 0x060000D5 RID: 213 RVA: 0x0000C2E8 File Offset: 0x0000A4E8
        public int read_memory_abstract(uint address, uint size, uint cnt, ref byte[] buffer)
        {
            int result = 0;
            int i = 0;
            while ((long)i < (long)((ulong)(size * cnt)))
            {
                buffer[i] = 0;
                i++;
            }
            uint command = this.access_memory_command(size, false, this.dm.support_increment, false);
            bool updateaddr = true;
            int index = 0;
            for (uint j = 0U; j < cnt; j += 1U)
            {
                if (updateaddr)
                {
                    result = this.write_abstract_arg(1, 32, address + j * size);
                    if (result < 0)
                    {
                        Console.WriteLine("mem read fail 1");
                        return result;
                    }
                }
                result = this.execute_abstract_command(command);
                if (this.dm.support_increment)
                {
                    if (result < 0)
                    {
                        this.dm.support_increment = false;
                        command = this.access_memory_command(size, false, this.dm.support_increment, false);
                        result = this.execute_abstract_command(command);
                        if (result < 0)
                        {
                            Console.WriteLine("mem read fail 2");
                            return result;
                        }
                    }
                    else if (this.read_adstract_arg(1, 32) == address + size)
                    {
                        Console.WriteLine("auto increment");
                    }
                    else
                    {
                        Console.WriteLine("auto increment fail!!!");
                        this.dm.support_increment = false;
                    }
                }
                if (result < 0)
                {
                    Console.WriteLine("mem read fail 3");
                    return result;
                }
                uint value = this.read_adstract_arg(0, 32);
                int k = 0;
                while ((long)k < (long)((ulong)size))
                {
                    buffer[index] = (byte)(value >> k);
                    index++;
                    k++;
                }
            }
            return result;
        }

        // Token: 0x060000D6 RID: 214 RVA: 0x0000C426 File Offset: 0x0000A626
        private uint bits(uint value, int hi, int lo)
        {
            return (uint)(((ulong)value >> lo) & ((1UL << hi + 1 - lo) - 1UL));
        }

        // Token: 0x060000D7 RID: 215 RVA: 0x0000C43F File Offset: 0x0000A63F
        private uint bit(uint value, int b)
        {
            return (value >> b) & 1U;
        }

        // Token: 0x060000D8 RID: 216 RVA: 0x0000C449 File Offset: 0x0000A649
        private uint inst_rd(uint r)
        {
            return this.bits(r, 4, 0) << 7;
        }

        // Token: 0x060000D9 RID: 217 RVA: 0x0000C456 File Offset: 0x0000A656
        private uint inst_rs1(uint r)
        {
            return this.bits(r, 4, 0) << 15;
        }

        // Token: 0x060000DA RID: 218 RVA: 0x0000C464 File Offset: 0x0000A664
        private uint inst_rs2(uint r)
        {
            return this.bits(r, 4, 0) << 20;
        }

        // Token: 0x060000DB RID: 219 RVA: 0x0000C472 File Offset: 0x0000A672
        private uint imm_i(uint r)
        {
            return this.bits(r, 11, 0) << 20;
        }

        // Token: 0x060000DC RID: 220 RVA: 0x0000C481 File Offset: 0x0000A681
        private uint imm_s(uint r)
        {
            return (this.bits(r, 11, 5) << 25) | (this.bits(r, 4, 0) << 7);
        }

        // Token: 0x060000DD RID: 221 RVA: 0x0000C49C File Offset: 0x0000A69C
        private uint imm_b(uint r)
        {
            return (this.bits(r, 10, 5) << 25) | (this.bits(r, 4, 1) << 8) | (this.bit(r, 11) << 7) | (this.bit(r, 12) << 31);
        }

        // Token: 0x060000DE RID: 222 RVA: 0x0000C4D0 File Offset: 0x0000A6D0
        private uint imm_u(uint r)
        {
            return this.bits(r, 31, 12) << 12;
        }

        // Token: 0x060000DF RID: 223 RVA: 0x0000C4E0 File Offset: 0x0000A6E0
        private uint imm_j(uint r)
        {
            return (this.bits(r, 19, 12) << 12) | (this.bits(r, 10, 1) << 21) | (this.bit(r, 11) << 20) | (this.bit(r, 20) << 31);
        }

        // Token: 0x060000E0 RID: 224 RVA: 0x0000C518 File Offset: 0x0000A718
        private uint jal(uint rd, uint imm)
        {
            return this.imm_j(imm) | this.inst_rd(rd) | 111U;
        }

        // Token: 0x060000E1 RID: 225 RVA: 0x0000C52C File Offset: 0x0000A72C
        private uint csrsi(uint csr, uint imm)
        {
            return this.imm_i(csr) | this.inst_rs1(imm) | 24691U;
        }

        // Token: 0x060000E2 RID: 226 RVA: 0x0000C543 File Offset: 0x0000A743
        private uint sw(uint src, uint baseaddr, ushort offset)
        {
            return this.imm_s((uint)offset) | this.inst_rs2(src) | this.inst_rs1(baseaddr) | 8227U;
        }

        // Token: 0x060000E3 RID: 227 RVA: 0x0000C562 File Offset: 0x0000A762
        private uint sd(uint src, uint baseaddr, ushort offset)
        {
            return this.imm_s((uint)offset) | this.inst_rs2(src) | this.inst_rs1(baseaddr) | 12338U;
        }

        // Token: 0x060000E4 RID: 228 RVA: 0x0000C581 File Offset: 0x0000A781
        private uint sh(uint src, uint baseaddr, ushort offset)
        {
            return this.imm_s((uint)offset) | this.inst_rs2(src) | this.inst_rs1(baseaddr) | 4146U;
        }

        // Token: 0x060000E5 RID: 229 RVA: 0x0000C5A0 File Offset: 0x0000A7A0
        private uint sb(uint src, uint baseaddr, ushort offset)
        {
            return this.imm_s((uint)offset) | this.inst_rs2(src) | this.inst_rs1(baseaddr) | 35U;
        }

        // Token: 0x060000E6 RID: 230 RVA: 0x0000C5BC File Offset: 0x0000A7BC
        private uint lw(uint rd, uint baseaddr, ushort offset)
        {
            return this.imm_i((uint)offset) | this.inst_rd(rd) | this.inst_rs1(baseaddr) | 8195U;
        }

        // Token: 0x060000E7 RID: 231 RVA: 0x0000C5DB File Offset: 0x0000A7DB
        private uint ld(uint rd, uint baseaddr, ushort offset)
        {
            return this.imm_i((uint)offset) | this.inst_rd(rd) | this.inst_rs1(baseaddr) | 12291U;
        }

        // Token: 0x060000E8 RID: 232 RVA: 0x0000C5FA File Offset: 0x0000A7FA
        private uint lh(uint rd, uint baseaddr, ushort offset)
        {
            return this.imm_i((uint)offset) | this.inst_rd(rd) | this.inst_rs1(baseaddr) | 4099U;
        }

        // Token: 0x060000E9 RID: 233 RVA: 0x0000C619 File Offset: 0x0000A819
        private uint lb(uint rd, uint baseaddr, ushort offset)
        {
            return this.imm_i((uint)offset) | this.inst_rd(rd) | this.inst_rs1(baseaddr) | 3U;
        }

        // Token: 0x060000EA RID: 234 RVA: 0x0000C634 File Offset: 0x0000A834
        private uint csrw(uint src, uint csr)
        {
            return this.imm_i(csr) | this.inst_rs1(src) | 4211U;
        }

        // Token: 0x060000EB RID: 235 RVA: 0x0000C64B File Offset: 0x0000A84B
        private uint addi(uint dest, uint src, ushort imm)
        {
            return this.imm_i((uint)imm) | this.inst_rd(dest) | this.inst_rs1(src) | 19U;
        }

        // Token: 0x060000EC RID: 236 RVA: 0x0000C667 File Offset: 0x0000A867
        private uint csrr(uint rd, uint csr)
        {
            return this.imm_i(csr) | this.inst_rd(rd) | 8307U;
        }

        // Token: 0x060000ED RID: 237 RVA: 0x0000C67E File Offset: 0x0000A87E
        private uint csrrs(uint rd, uint rs, uint csr)
        {
            return this.imm_i(csr) | this.inst_rd(rd) | this.inst_rs1(rs) | 8307U;
        }

        // Token: 0x060000EE RID: 238 RVA: 0x0000C69D File Offset: 0x0000A89D
        private uint csrrw(uint rd, uint rs, uint csr)
        {
            return this.imm_i(csr) | this.inst_rd(rd) | this.inst_rs1(rs) | 4211U;
        }

        // Token: 0x060000EF RID: 239 RVA: 0x0000C6BC File Offset: 0x0000A8BC
        private uint csrrci(uint rd, uint zimm, uint csr)
        {
            return this.imm_i(csr) | this.inst_rd(rd) | this.inst_rs1(zimm) | 28787U;
        }

        // Token: 0x060000F0 RID: 240 RVA: 0x0000C6DB File Offset: 0x0000A8DB
        private uint csrrsi(uint rd, uint zimm, uint csr)
        {
            return this.imm_i(csr) | this.inst_rd(rd) | this.inst_rs1(zimm) | 24691U;
        }

        // Token: 0x060000F1 RID: 241 RVA: 0x0000C6FA File Offset: 0x0000A8FA
        private uint fsw(uint src, uint baseaddr, ushort offset)
        {
            return this.imm_s((uint)offset) | this.inst_rs2(src) | this.inst_rs1(baseaddr) | 8231U;
        }

        // Token: 0x060000F2 RID: 242 RVA: 0x0000C719 File Offset: 0x0000A919
        private uint fsd(uint src, uint baseaddr, ushort offset)
        {
            return this.imm_s((uint)offset) | this.inst_rs2(src) | this.inst_rs1(baseaddr) | 12327U;
        }

        // Token: 0x060000F3 RID: 243 RVA: 0x0000C738 File Offset: 0x0000A938
        private uint flw(uint dest, uint baseaddr, ushort offset)
        {
            return this.imm_i((uint)offset) | this.inst_rs2(dest) | this.inst_rs1(baseaddr) | 8199U;
        }

        // Token: 0x060000F4 RID: 244 RVA: 0x0000C757 File Offset: 0x0000A957
        private uint fld(uint dest, uint baseaddr, ushort offset)
        {
            return this.imm_i((uint)offset) | this.inst_rs2(dest) | this.inst_rs1(baseaddr) | 12295U;
        }

        // Token: 0x060000F5 RID: 245 RVA: 0x0000C776 File Offset: 0x0000A976
        private uint fmv_x_w(uint dest, uint src)
        {
            return this.inst_rs1(src) | this.inst_rd(dest) | 3758096467U;
        }

        // Token: 0x060000F6 RID: 246 RVA: 0x0000C78D File Offset: 0x0000A98D
        private uint fmv_x_d(uint dest, uint src)
        {
            return this.inst_rs1(src) | this.inst_rd(dest) | 3791650899U;
        }

        // Token: 0x060000F7 RID: 247 RVA: 0x0000C7A4 File Offset: 0x0000A9A4
        private uint fmv_w_x(uint dest, uint src)
        {
            return this.inst_rs1(src) | this.inst_rd(dest) | 4026531923U;
        }

        // Token: 0x060000F8 RID: 248 RVA: 0x0000C7BB File Offset: 0x0000A9BB
        private uint fmv_d_x(uint dest, uint src)
        {
            return this.inst_rs1(src) | this.inst_rd(dest) | 4060086355U;
        }

        // Token: 0x060000F9 RID: 249 RVA: 0x0000C7D2 File Offset: 0x0000A9D2
        private uint ebreak()
        {
            return 1048691U;
        }

        // Token: 0x060000FA RID: 250 RVA: 0x0000C7D9 File Offset: 0x0000A9D9
        private uint ebreak_c()
        {
            return 36866U;
        }

        // Token: 0x060000FB RID: 251 RVA: 0x0000C7E0 File Offset: 0x0000A9E0
        private uint wfi()
        {
            return 273678451U;
        }

        // Token: 0x060000FC RID: 252 RVA: 0x0000C7E7 File Offset: 0x0000A9E7
        private uint fence_i()
        {
            return 4111U;
        }

        // Token: 0x060000FD RID: 253 RVA: 0x0000C7EE File Offset: 0x0000A9EE
        private uint fence()
        {
            return 15U;
        }

        // Token: 0x060000FE RID: 254 RVA: 0x0000C7F2 File Offset: 0x0000A9F2
        private uint lui(uint dest, uint imm)
        {
            return this.imm_u(imm) | this.inst_rd(dest) | 55U;
        }

        // Token: 0x060000FF RID: 255 RVA: 0x0000C806 File Offset: 0x0000AA06
        private uint xori(uint dest, uint src, ushort imm)
        {
            return this.imm_i((uint)imm) | this.inst_rd(dest) | this.inst_rs1(src) | 16403U;
        }

        // Token: 0x06000100 RID: 256 RVA: 0x0000C825 File Offset: 0x0000AA25
        private uint srli(uint dest, uint src, byte shamt)
        {
            return this.inst_rs2((uint)shamt) | this.inst_rd(dest) | this.inst_rs1(src) | 20499U;
        }

        // Token: 0x06000101 RID: 257 RVA: 0x0000C844 File Offset: 0x0000AA44
        private uint auipc(uint dest)
        {
            return this.inst_rd(dest) | 23U;
        }

        // Token: 0x06000102 RID: 258 RVA: 0x0000C850 File Offset: 0x0000AA50
        private uint vsetvli(uint dest, uint src, byte imm)
        {
            return (this.bits((uint)imm, 10, 0) << 20) | this.inst_rd(dest) | this.inst_rs1(src) | 28759U;
        }

        // Token: 0x06000103 RID: 259 RVA: 0x0000C875 File Offset: 0x0000AA75
        private uint vmv_x_s(uint rd, uint vs2)
        {
            return this.inst_rs2(vs2) | this.inst_rd(rd) | 1107304535U;
        }

        // Token: 0x06000104 RID: 260 RVA: 0x0000C88C File Offset: 0x0000AA8C
        private uint vmv_s_x(uint vd, uint vs2)
        {
            return this.inst_rs1(vs2) | this.inst_rd(vd) | 1107320919U;
        }

        // Token: 0x06000105 RID: 261 RVA: 0x0000C8A3 File Offset: 0x0000AAA3
        private uint vslide1down_vx(uint vd, uint vs2, uint rs1, uint vm)
        {
            return ((vm & 1U) << 25) | this.inst_rs1(rs1) | this.inst_rs2(vs2) | this.inst_rd(vd) | 1006657623U;
        }

        // Token: 0x06000106 RID: 262 RVA: 0x0000C8CC File Offset: 0x0000AACC
        public void init_program()
        {
            this.program.instruction_count = 0;
            for (int i = 0; i < 32; i++)
            {
                this.program.debug_buff[i] = uint.MaxValue;
                this.program.writes_xreg[i] = false;
            }
        }

        // Token: 0x06000107 RID: 263 RVA: 0x0000C910 File Offset: 0x0000AB10
        public int insert_program(uint ins)
        {
            if (this.program.instruction_count > this.dm.progbufsize)
            {
                Console.WriteLine("fail to insert instruction");
                return -1;
            }
            this.program.debug_buff[this.program.instruction_count] = ins;
            this.program.instruction_count++;
            return 0;
        }

        // Token: 0x06000108 RID: 264 RVA: 0x0000C96D File Offset: 0x0000AB6D
        public int program_fence_i()
        {
            return this.insert_program(this.fence_i());
        }

        // Token: 0x06000109 RID: 265 RVA: 0x0000C97B File Offset: 0x0000AB7B
        public int program_fence()
        {
            return this.insert_program(this.fence());
        }

        // Token: 0x0600010A RID: 266 RVA: 0x0000C989 File Offset: 0x0000AB89
        public int program_ebreak()
        {
            if (this.program.instruction_count == this.dm.progbufsize)
            {
                return 0;
            }
            return this.insert_program(this.ebreak());
        }

        // Token: 0x0600010B RID: 267 RVA: 0x0000C9B1 File Offset: 0x0000ABB1
        public int program_lbr(uint d, uint b, ushort offset)
        {
            return this.insert_program(this.lb(d, b, offset));
        }

        // Token: 0x0600010C RID: 268 RVA: 0x0000C9C2 File Offset: 0x0000ABC2
        public int program_ldr(uint d, uint b, ushort offset)
        {
            return this.insert_program(this.ld(d, b, offset));
        }

        // Token: 0x0600010D RID: 269 RVA: 0x0000C9D3 File Offset: 0x0000ABD3
        public int program_lwr(uint d, uint b, ushort offset)
        {
            return this.insert_program(this.lw(d, b, offset));
        }

        // Token: 0x0600010E RID: 270 RVA: 0x0000C9E4 File Offset: 0x0000ABE4
        public int program_lhr(uint d, uint b, ushort offset)
        {
            return this.insert_program(this.lh(d, b, offset));
        }

        // Token: 0x0600010F RID: 271 RVA: 0x0000C9F5 File Offset: 0x0000ABF5
        public int program_sbr(uint d, uint b, ushort offset)
        {
            return this.insert_program(this.sb(d, b, offset));
        }

        // Token: 0x06000110 RID: 272 RVA: 0x0000CA06 File Offset: 0x0000AC06
        public int program_shr(uint d, uint b, ushort offset)
        {
            return this.insert_program(this.sh(d, b, offset));
        }

        // Token: 0x06000111 RID: 273 RVA: 0x0000CA17 File Offset: 0x0000AC17
        public int program_swr(uint d, uint b, ushort offset)
        {
            return this.insert_program(this.sw(d, b, offset));
        }

        // Token: 0x06000112 RID: 274 RVA: 0x0000CA28 File Offset: 0x0000AC28
        public int program_sdr(uint d, uint b, ushort offset)
        {
            return this.insert_program(this.sd(d, b, offset));
        }

        // Token: 0x06000113 RID: 275 RVA: 0x0000CA39 File Offset: 0x0000AC39
        public int program_addi(uint d, uint s, ushort u)
        {
            return this.insert_program(this.addi(d, s, u));
        }

        // Token: 0x06000114 RID: 276 RVA: 0x0000CA4A File Offset: 0x0000AC4A
        public int riscv_write_debug_buffer(int index, uint data)
        {
            if (this.dm.progbuf_cache[index] != data)
            {
                if (this.dmi_write((uint)(32 + index), data) < 0)
                {
                    return -1;
                }
                this.dm.progbuf_cache[index] = data;
            }
            return 0;
        }

        // Token: 0x06000115 RID: 277 RVA: 0x0000CA7C File Offset: 0x0000AC7C
        public int riscv_program_write()
        {
            for (int i = 0; i < this.program.instruction_count; i++)
            {
                if (this.riscv_write_debug_buffer(i, this.program.debug_buff[i]) < 0)
                {
                    return -1;
                }
            }
            return 0;
        }

        // Token: 0x06000116 RID: 278 RVA: 0x0000CABC File Offset: 0x0000ACBC
        public int riscv_execute_debug_buffer()
        {
            uint run = 0U;
            run |= 2097152U;
            run |= 262144U;
            run |= 4096U;
            return this.execute_abstract_command(run);
        }

        // Token: 0x06000117 RID: 279 RVA: 0x0000CAEC File Offset: 0x0000ACEC
        public int riscv_program_exec()
        {
            uint[] saved_regs = new uint[32];
            for (uint i = 4097U; i < 4127U; i += 1U)
            {
                if (this.program.writes_xreg[(int)(i - 4096U)])
                {
                    Console.WriteLine("save reg 0x" + i.ToString("X"));
                    int result = this.register_read_abstract(i, ref saved_regs[(int)i]);
                    if (result < 0)
                    {
                        return result;
                    }
                }
            }
            if (this.program_ebreak() < 0)
            {
                Console.WriteLine("fail to insert ebreak");
                return -1;
            }
            if (this.riscv_program_write() < 0)
            {
                Console.WriteLine("fail to load inst");
                return -1;
            }
            if (this.riscv_execute_debug_buffer() < 0)
            {
                Console.WriteLine("fail to exec inst");
                return -1;
            }
            for (uint j = 4097U; j < 4127U; j += 1U)
            {
                if (this.program.writes_xreg[(int)(j - 4096U)])
                {
                    Console.WriteLine("reback reg 0x" + j.ToString("X"));
                    this.register_write_abstract(j, saved_regs[(int)j]);
                }
            }
            return 0;
        }

        // Token: 0x06000118 RID: 280 RVA: 0x0000CBEB File Offset: 0x0000ADEB
        public int execute_fence()
        {
            this.init_program();
            this.program_fence_i();
            this.program_fence();
            if (this.riscv_program_exec() < 0)
            {
                Console.WriteLine("fail to execute pre-fence");
            }
            return 0;
        }

        // Token: 0x06000119 RID: 281 RVA: 0x0000CC18 File Offset: 0x0000AE18
        public int read_memory_progbuf_one(uint address, uint size, ref byte[] buffer)
        {
            int result = 0;
            uint s0 = 0U;
            if (this.register_read_abstract(4104U, ref s0) < 0)
            {
                return -1;
            }
            this.init_program();
            switch (size)
            {
            case 1U:
                this.program_lbr(4104U, 4104U, 0);
                break;
            case 2U:
                this.program_lhr(4104U, 4104U, 0);
                break;
            case 3U:
                break;
            case 4U:
                this.program_lwr(4104U, 4104U, 0);
                break;
            default:
                if (size == 8U)
                {
                    this.program_ldr(4104U, 4104U, 0);
                }
                break;
            }
            if (this.program_ebreak() < 0)
            {
                Console.WriteLine("fail to insert ebreak");
                return -1;
            }
            if (this.riscv_program_write() < 0)
            {
                Console.WriteLine("fail to load inst");
                return -1;
            }
            if (this.write_abstract_arg(0, 32, address) < 0)
            {
                Console.WriteLine("fail to set S0");
                return -2;
            }
            uint cmd = 0U;
            cmd |= 2097152U;
            cmd |= 131072U;
            cmd |= 65536U;
            cmd |= 262144U;
            cmd |= 4104U;
            if (this.execute_abstract_command(cmd) < 0)
            {
                result = -2;
            }
            uint value = 0U;
            if (this.start_debug == 1)
            {
                value = this.read_adstract_arg(0, 32);
                Console.WriteLine("addr = " + value.ToString("X"));
                this.register_read_abstract(4104U, ref value);
                Console.WriteLine("S0 " + value.ToString("X"));
            }
            if (result >= 0)
            {
                result = this.register_read_abstract(4104U, ref value);
                if (this.start_debug == 1)
                {
                    Console.WriteLine("read one " + value.ToString("X"));
                }
                if (result >= 0)
                {
                    int i = 0;
                    while ((long)i < (long)((ulong)size))
                    {
                        buffer[i] = (byte)(value >> i * 8);
                        i++;
                    }
                }
            }
            return this.register_write_abstract(4104U, s0);
        }

        // Token: 0x0600011A RID: 282 RVA: 0x0000CDEC File Offset: 0x0000AFEC
        public int read_memory_progbuf_inner(uint address, uint size, uint cnt, ref byte[] buffer, ushort increment)
        {
            if (this.start_debug == 1)
            {
                Console.WriteLine("inner: set address to s0");
            }
            int result = this.register_write_abstract(4104U, address);
            if (result < 0)
            {
                return -1;
            }
            if (increment == 0)
            {
                if (this.start_debug == 1)
                {
                    Console.WriteLine("inner: clr s2");
                }
                if (this.register_write_abstract(4114U, 0U) < 0)
                {
                    return -1;
                }
            }
            uint cmd = 0U;
            cmd |= 2097152U;
            cmd |= 131072U;
            cmd |= 262144U;
            cmd |= 4105U;
            if (this.start_debug == 1)
            {
                Console.WriteLine("inner: execute read s1 cmd, and run");
            }
            if (this.execute_abstract_command(cmd) < 0)
            {
                return -2;
            }
            uint value = 0U;
            if (cnt != 1U)
            {
                if (this.start_debug == 1)
                {
                    Console.WriteLine("inner: write auto +1");
                }
                if (this.dmi_write(24U, 1U) < 0)
                {
                    result = -2;
                }
                if (result >= 0)
                {
                    if (this.start_debug == 1)
                    {
                        Console.WriteLine("inner: read data0");
                    }
                    result = this.dmi_read_exec(4U, ref value);
                }
                uint next_index;
                for (uint index = 0U; index < cnt; index = next_index)
                {
                    uint read_addr = address + index * (uint)increment;
                    uint reads = 0U;
                    this.gsv_bus.pop_idx = 0U;
                    this.gsv_bus.push_idx = 0U;
                    this.gsv_bus.return_tap_state = 12;
                    for (uint i = index; i < cnt; i += 1U)
                    {
                        this.dmi_add_batch_read(4U);
                        reads += 1U;
                        if ((ulong)reads >= (ulong)((long)this.batch_size))
                        {
                            break;
                        }
                    }
                    if (this.start_debug == 1)
                    {
                        Console.WriteLine("inner: push idx = " + this.gsv_bus.push_idx.ToString() + ", pop idx = " + this.gsv_bus.pop_idx.ToString());
                        Console.WriteLine("index = " + index.ToString() + ", read addr = " + read_addr.ToString("X"));
                    }
                    this.gsv_bus.jtag_execute_queue();
                    byte[] tmp_data = new byte[4096];
                    int j = 0;
                    while ((long)j < (long)((ulong)this.gsv_bus.pop_idx))
                    {
                        if ((this.gsv_bus.ftInBuff[j] & 1) != 0)
                        {
                            tmp_data[j] = 1;
                        }
                        else
                        {
                            tmp_data[j] = 0;
                        }
                        j++;
                    }
                    ulong[] tmp64 = new ulong[32];
                    for (int k = 0; k < 32; k++)
                    {
                        tmp64[k] = 0UL;
                    }
                    int l = 0;
                    while ((long)l < (long)((ulong)this.gsv_bus.pop_idx))
                    {
                        if (tmp_data[l] == 1)
                        {
                            tmp64[l / 41] |= 1UL << l % 41;
                        }
                        l++;
                    }
                    uint abstractcs = 0U;
                    if (this.dmi_read(22U, ref abstractcs) < 0)
                    {
                        return -3;
                    }
                    int start = Environment.TickCount;
                    while ((abstractcs & 4096U) != 0U)
                    {
                        if (this.dmi_read(22U, ref abstractcs) < 0)
                        {
                            return -3;
                        }
                        if (Math.Abs(Environment.TickCount - start) > 50)
                        {
                            return -7;
                        }
                    }
                    next_index = index;
                    uint error = (abstractcs & 1792U) >> 8;
                    if (error == 0U)
                    {
                        next_index = index + reads;
                    }
                    else if (error == 1U)
                    {
                        Console.WriteLine("BUSY!!!");
                        this.EXECUTE_DELAY += this.EXECUTE_DELAY / 10 + 1;
                        this.dmi_write(22U, 1792U);
                        this.dmi_write(24U, 0U);
                        uint dmidata0 = 0U;
                        uint dmidata = 0U;
                        if (this.dmi_read(4U, ref dmidata0) < 0)
                        {
                            return -4;
                        }
                        if (this.dmi_read(5U, ref dmidata) < 0)
                        {
                            return -4;
                        }
                        if (increment == 0)
                        {
                            uint counter = 0U;
                            result = this.register_read_abstract(4114U, ref counter);
                            next_index = counter;
                        }
                        else
                        {
                            uint next_addr = 0U;
                            result = this.register_read_abstract(4104U, ref next_addr);
                            next_index = (next_addr - address) / (uint)increment;
                        }
                        if (result < 0)
                        {
                            return -5;
                        }
                        int c = 0;
                        while ((long)c < (long)((ulong)size))
                        {
                            buffer[(int)(checked((IntPtr)(unchecked((ulong)(next_index - 2U * size) + (ulong)((long)c)))))] = (byte)(dmidata0 >> c * 8);
                            c++;
                        }
                        int c2 = 0;
                        while ((long)c2 < (long)((ulong)size))
                        {
                            buffer[(int)(checked((IntPtr)(unchecked((ulong)(next_index - size) + (ulong)((long)c2)))))] = (byte)(dmidata >> c2 * 8);
                            c2++;
                        }
                        this.dmi_write_exec(23U, cmd, true);
                        next_index += 1U;
                        this.dmi_write(24U, 1U);
                    }
                    if (this.start_debug == 1)
                    {
                        for (int m = 0; m < 16; m++)
                        {
                            Console.Write(((uint)(tmp64[m] >> 2)).ToString("X8") + ", ");
                        }
                        Console.WriteLine("over 2 transfer byte, next = " + next_index.ToString() + ", index = " + index.ToString());
                    }
                    int n = 0;
                    while ((long)n < (long)((ulong)(next_index - index)))
                    {
                        int i2 = 0;
                        while ((long)i2 < (long)((ulong)size))
                        {
                            buffer[(int)(checked((IntPtr)(unchecked((long)n * (long)((ulong)size) + (long)i2 + (long)((ulong)(index * size))))))] = (byte)((uint)(tmp64[n] >> 2) >> i2 * 8);
                            i2++;
                        }
                        n++;
                    }
                }
                this.dmi_write(24U, 0U);
                return result;
            }
            result = this.register_read_abstract(4105U, ref value);
            if (result < 0)
            {
                return result;
            }
            int k2 = 0;
            while ((long)k2 < (long)((ulong)size))
            {
                buffer[k2] = (byte)(value >> k2 * 8);
                k2++;
            }
            return 0;
        }

        // Token: 0x0600011B RID: 283 RVA: 0x0000D2C4 File Offset: 0x0000B4C4
        public int read_memory_progbuf(uint address, uint size, uint cnt, ref byte[] buffer, ushort increment)
        {
            this.select_dmi();
            int i = 0;
            while ((long)i < (long)((ulong)(size * cnt)))
            {
                buffer[i] = 0;
                i++;
            }
            if (this.start_debug == 1)
            {
                Console.WriteLine("execute_fence start");
            }
            if (this.execute_fence() < 0)
            {
                return -1;
            }
            if (this.start_debug == 1)
            {
                Console.WriteLine("execute_fence finished");
            }
            if (cnt == 1U)
            {
                return this.read_memory_progbuf_one(address, size, ref buffer);
            }
            uint s0 = 0U;
            uint s = 0U;
            uint s2 = 0U;
            if (this.start_debug == 1)
            {
                Console.WriteLine("save s0/1/2");
            }
            if (this.register_read_abstract(4104U, ref s0) < 0)
            {
                return -1;
            }
            if (this.register_read_abstract(4105U, ref s) < 0)
            {
                return -1;
            }
            if (this.register_read_abstract(4114U, ref s2) < 0)
            {
                return -1;
            }
            this.init_program();
            switch (size)
            {
            case 1U:
                this.program_lbr(4105U, 4104U, 0);
                break;
            case 2U:
                this.program_lhr(4105U, 4104U, 0);
                break;
            case 3U:
                break;
            case 4U:
                this.program_lwr(4105U, 4104U, 0);
                break;
            default:
                if (size == 8U)
                {
                    this.program_ldr(4105U, 4104U, 0);
                }
                break;
            }
            if (increment == 0)
            {
                this.program_addi(4114U, 4114U, 1);
            }
            else
            {
                this.program_addi(4104U, 4104U, increment);
            }
            if (this.program_ebreak() < 0)
            {
                Console.WriteLine("fail to insert ebreak");
                return -1;
            }
            if (this.start_debug == 1)
            {
                Console.WriteLine("write program buffer");
            }
            if (this.riscv_program_write() < 0)
            {
                Console.WriteLine("fail to load inst");
                return -1;
            }
            if (this.start_debug == 1)
            {
                Console.WriteLine("inner start");
            }
            int result = this.read_memory_progbuf_inner(address, size, cnt, ref buffer, increment);
            if (this.start_debug == 1)
            {
                Console.WriteLine("inner finished");
            }
            if (result < 0)
            {
                if (this.start_debug == 1)
                {
                    Console.WriteLine("inner fail, switch to 1by1");
                }
                byte[] buff_i = new byte[1];
                int j = 0;
                while ((long)j < (long)((ulong)cnt))
                {
                    result = this.read_memory_progbuf_one(address, size, ref buff_i);
                    if (result < 0)
                    {
                        Console.WriteLine("fail ccccc");
                        return -6;
                    }
                    buffer[j] = buff_i[0];
                    j++;
                }
                result = 0;
            }
            if (this.start_debug == 1)
            {
                Console.WriteLine("restore s0/1/2");
            }
            this.register_write_abstract(4104U, s0);
            this.register_write_abstract(4105U, s);
            if (increment == 0)
            {
                this.register_write_abstract(4114U, s2);
            }
            return result;
        }

        // Token: 0x0600011C RID: 284 RVA: 0x0000D530 File Offset: 0x0000B730
        public int write_memory_programbuf(uint address, uint size, uint cnt, byte[] buffer)
        {
            int result = 0;
            this.select_dmi();
            uint s0 = 0U;
            uint s = 0U;
            if (this.start_debug == 1)
            {
                Console.WriteLine("save s0/1/2");
            }
            if (this.register_read_abstract(4104U, ref s0) < 0)
            {
                return -1;
            }
            if (this.register_read_abstract(4105U, ref s) < 0)
            {
                return -1;
            }
            this.init_program();
            switch (size)
            {
            case 1U:
                this.program_sbr(4105U, 4104U, 0);
                break;
            case 2U:
                this.program_shr(4105U, 4104U, 0);
                break;
            case 3U:
                break;
            case 4U:
                this.program_swr(4105U, 4104U, 0);
                break;
            default:
                if (size == 8U)
                {
                    this.program_sdr(4105U, 4104U, 0);
                }
                break;
            }
            this.program_addi(4104U, 4104U, (ushort)size);
            if (this.program_ebreak() < 0)
            {
                Console.WriteLine("fail to insert ebreak");
                return -1;
            }
            if (this.start_debug == 1)
            {
                Console.WriteLine("write program buffer");
            }
            if (this.riscv_program_write() < 0)
            {
                Console.WriteLine("fail to load inst");
                return -1;
            }
            uint cur_addr = address;
            uint fin_addr = address + size * cnt;
            bool setup_needed = true;
            while (cur_addr < fin_addr)
            {
                uint num = (cur_addr - address) / size;
                int writes = 0;
                this.gsv_bus.pop_idx = 0U;
                this.gsv_bus.push_idx = 0U;
                this.gsv_bus.return_tap_state = 12;
                for (uint i = num; i < cnt; i += 1U)
                {
                    uint offset = size * i;
                    uint value = 0U;
                    if (size == 1U)
                    {
                        for (int j = 0; j < 4; j++)
                        {
                            value |= (uint)((uint)buffer[(int)offset] << 8 * j);
                        }
                    }
                    else
                    {
                        int k = 0;
                        while ((long)k < (long)((ulong)size))
                        {
                            value |= (uint)((uint)buffer[(int)(checked((IntPtr)(unchecked((ulong)offset + (ulong)((long)k)))))] << 8 * k);
                            k++;
                        }
                    }
                    if (setup_needed)
                    {
                        if (this.start_debug == 1)
                        {
                            Console.WriteLine("setup: address = " + (address + offset).ToString("X"));
                        }
                        if (this.register_write_abstract(4104U, address + offset) < 0)
                        {
                            Console.WriteLine("fail set addr to S0");
                            return -1;
                        }
                        this.dmi_write(4U, value);
                        uint cmd = 0U;
                        cmd |= 2097152U;
                        cmd |= 131072U;
                        cmd |= 262144U;
                        cmd |= 65536U;
                        cmd |= 4105U;
                        if (this.start_debug == 1)
                        {
                            Console.WriteLine("execute program write cmd");
                        }
                        if (this.execute_abstract_command(cmd) < 0)
                        {
                            return -2;
                        }
                        this.dmi_write(24U, 1U);
                        setup_needed = false;
                        this.gsv_bus.pop_idx = 0U;
                        this.gsv_bus.push_idx = 0U;
                        this.gsv_bus.return_tap_state = 12;
                        writes++;
                    }
                    else
                    {
                        this.dmi_add_batch_write(4U, value);
                        writes++;
                        if (writes >= this.batch_size)
                        {
                            break;
                        }
                    }
                }
                this.gsv_bus.jtag_execute_queue();
                uint abstractcs = 0U;
                uint addr_in = 0U;
                uint data_in = 0U;
                bool busy = false;
                if (this.dmi_scan(ref addr_in, ref data_in, riscv.DMI_OPS.DMI_OP_READ, 22U, 0U, false) == riscv.DMI_STATUS.DMI_ST_BUSY)
                {
                    busy = true;
                    Console.WriteLine("busy");
                }
                if (this.dmi_read(22U, ref abstractcs) < 0)
                {
                    return -3;
                }
                int times = 0;
                while ((abstractcs & 4096U) != 0U)
                {
                    if (this.dmi_read(22U, ref abstractcs) < 0)
                    {
                        return -3;
                    }
                    if (times++ > 10)
                    {
                        return -7;
                    }
                }
                uint error = (abstractcs & 1792U) >> 8;
                if (error == 0U && !busy)
                {
                    cur_addr += (uint)(writes * (int)size);
                }
                else
                {
                    if (error != 1U && !busy)
                    {
                        Console.WriteLine("ERROR...");
                        this.dmi_write(22U, 1792U);
                        result = -2;
                        break;
                    }
                    Console.WriteLine("BUSY...");
                    this.EXECUTE_DELAY += this.EXECUTE_DELAY / 10 + 1;
                    this.dmi_write(22U, 1792U);
                    this.dmi_write(24U, 0U);
                    if (this.register_read_abstract(4104U, ref cur_addr) < 0)
                    {
                        return -5;
                    }
                    setup_needed = true;
                }
            }
            this.dmi_write(24U, 0U);
            this.register_write_abstract(4104U, s0);
            this.register_write_abstract(4105U, s);
            if (this.execute_fence() < 0)
            {
                return -1;
            }
            return result;
        }

        // Token: 0x0600011D RID: 285 RVA: 0x0000D934 File Offset: 0x0000BB34
        public int run_algorithm(uint pc, int params_num, uint[] params_tbl, int timeout, bool skip)
        {
            uint save_pc = 0U;
            uint tmp = 0U;
            uint[] save_params_tbl = new uint[8];
            if (this.start_debug == 1)
            {
                Console.WriteLine("run_algorithm pc = 0x" + pc.ToString("x8"));
            }
            int result = this.register_read_abstract(1969U, ref save_pc);
            if (result < 0)
            {
                return -1;
            }
            if (this.start_debug == 1)
            {
                Console.WriteLine("save pc = " + save_pc.ToString("x8"));
            }
            int num = 0;
            uint i = 4106U;
            while (i <= 4113U && num < params_num)
            {
                if (!skip && this.register_read_abstract(i, ref save_params_tbl[num]) < 0)
                {
                    return -1;
                }
                if (this.register_write_abstract(i, params_tbl[num]) < 0)
                {
                    return -1;
                }
                if (this.start_debug == 1)
                {
                    Console.WriteLine("write " + i.ToString("x4") + " = 0x" + params_tbl[num].ToString("x8"));
                }
                num++;
                i += 1U;
            }
            uint mstatus = 0U;
            result = this.register_read_abstract(768U, ref mstatus);
            if (result < 0)
            {
                return -1;
            }
            result = this.register_write_abstract(768U, mstatus & 4294967280U);
            if (result < 0)
            {
                return -1;
            }
            result = this.register_write_abstract(1969U, pc);
            if (result < 0)
            {
                return -1;
            }
            if (this.start_debug == 1)
            {
                Console.WriteLine("run");
            }
            result = this.riscv_run(false);
            int time = Environment.TickCount;
            for (;;)
            {
                result = this.dmstatus_read(ref tmp, true);
                if (result < 0)
                {
                    break;
                }
                if ((tmp & 262144U) != 0U)
                {
                    Console.WriteLine("wait program reset, clear, status = 0x" + tmp.ToString("X8"));
                    result = this.dmi_write(16U, this.set_hartsel(2415919105U, 0U));
                    if (result < 0)
                    {
                        return result;
                    }
                }
                if ((tmp & 512U) != 0U)
                {
                    goto Block_16;
                }
                if (Math.Abs(Environment.TickCount - time) > 1000)
                {
                    Console.WriteLine("dm status is " + tmp.ToString("X8"));
                }
                if (Math.Abs(Environment.TickCount - time) > timeout)
                {
                    goto Block_18;
                }
            }
            return -1;
            Block_16:
            Console.WriteLine("wait program stop, status = 0x" + tmp.ToString("X8"));
            Console.WriteLine("run time " + Math.Abs(Environment.TickCount - time).ToString());
            result = this.register_read_abstract(1969U, ref tmp);
            if (result < 0)
            {
                return -1;
            }
            Console.WriteLine("stop pc = " + tmp.ToString("x8"));
            result = this.register_write_abstract(768U, mstatus);
            if (result < 0)
            {
                return -1;
            }
            result = this.register_write_abstract(1969U, save_pc);
            if (result < 0)
            {
                return -1;
            }
            if (!skip)
            {
                num = 0;
                uint j = 4106U;
                while (j <= 4113U && num < params_num)
                {
                    if (this.register_write_abstract(j, save_params_tbl[num]) < 0)
                    {
                        return -1;
                    }
                    num++;
                    j += 1U;
                }
            }
            return result;
            Block_18:
            Console.WriteLine("run timeout!!!!");
            return -3;
        }

        // Token: 0x0600011E RID: 286 RVA: 0x0000DC0B File Offset: 0x0000BE0B
        public int riscv_halt()
        {
            return this.dmi_write(16U, this.set_hartsel(2147483649U, 0U));
        }

        // Token: 0x0600011F RID: 287 RVA: 0x0000DC24 File Offset: 0x0000BE24
        public int riscv_resume(bool reset)
        {
            int result = 0;
            this.flash_enable_xip();
            if (reset)
            {
                result = this.dmi_write(16U, this.set_hartsel(3U, 0U));
            }
            if (result < 0)
            {
                return -1;
            }
            Thread.Sleep(10);
            return this.dmi_write(16U, this.set_hartsel(1073741825U, 0U));
        }

        // Token: 0x06000120 RID: 288 RVA: 0x0000DC74 File Offset: 0x0000BE74
        public int riscv_run(bool step)
        {
            uint dcsr = 0U;
            if (this.register_read_abstract(1968U, ref dcsr) < 0)
            {
                return -1;
            }
            if (step)
            {
                dcsr |= 4U;
            }
            else
            {
                dcsr &= 4294967291U;
            }
            dcsr |= 32768U;
            dcsr |= 8192U;
            dcsr |= 4096U;
            if (this.register_write_abstract(1968U, dcsr) < 0)
            {
                return -1;
            }
            uint status = 0U;
            int result = this.dmstatus_read(ref status, true);
            if (result < 0)
            {
                return -1;
            }
            result = this.dmi_write(16U, this.set_hartsel(1073741825U, 0U));
            result = this.dmstatus_read(ref status, true);
            if (result < 0)
            {
                return -1;
            }
            result = this.dmi_write(16U, this.set_hartsel(1U, 0U));
            if (result < 0)
            {
                return -1;
            }
            result = this.dmstatus_read(ref status, true);
            if (result < 0)
            {
                return -1;
            }
            if (step)
            {
                result = this.riscv_halt();
            }
            return result;
        }

        // Token: 0x06000121 RID: 289 RVA: 0x0000DD38 File Offset: 0x0000BF38
        public int examine()
        {
            uint dtmcontrol = this.dtmcontrol_scan(0U);
            this.info = "";
            this.info = this.info + "dtm control = 0x" + dtmcontrol.ToString("X") + "\r\n";
            this.info = this.info + "    dmireset = " + ((dtmcontrol & 65536U) >> 16).ToString("X") + "\r\n";
            this.info = this.info + "    idle = " + ((dtmcontrol & 28672U) >> 12).ToString("X") + "\r\n";
            this.info = this.info + "    dmistate = " + ((dtmcontrol & 3072U) >> 10).ToString("X") + "\r\n";
            this.info = this.info + "    abits = " + ((dtmcontrol & 1008U) >> 4).ToString("X") + "\r\n";
            this.info = this.info + "    ver = " + (dtmcontrol & 15U).ToString("X") + "\r\n";
            this.dm.dtmcs_idle = (int)((dtmcontrol & 28672U) >> 12);
            this.dmi_write(16U, 0U);
            this.dmi_write(16U, 1U);
            this.dmi_write(16U, 134217665U);
            uint dmctrol = 0U;
            if (this.dmi_read(16U, ref dmctrol) < 0)
            {
                this.info += "fail to read dmctrol\r\n";
                return -1;
            }
            if ((dmctrol & 1U) == 0U)
            {
                this.info += "error: no dm device\r\n";
                return -2;
            }
            uint dmstatus = 0U;
            if (this.dmi_read(17U, ref dmstatus) < 0)
            {
                this.info += "fail to read dmstatus\r\n";
                return -1;
            }
            if ((dmstatus & 15U) != 2U && (dmstatus & 15U) != 3U)
            {
                return -2;
            }
            uint hartinfo = 0U;
            if (this.dmi_read(18U, ref hartinfo) < 0)
            {
                return -1;
            }
            this.dm.datasize = (byte)(hartinfo & 15U);
            this.dm.dataaccess = (byte)(hartinfo & 1U);
            this.dm.dataaddr = (ushort)(hartinfo & 4095U);
            this.info = string.Concat(new string[]
            {
                this.info,
                "datasize = ",
                this.dm.datasize.ToString(),
                ", dataaddr = ",
                this.dm.dataaddr.ToString(),
                ", data access = ",
                this.dm.dataaccess.ToString(),
                "\r\n"
            });
            if ((dmstatus & 128U) == 0U)
            {
                return -3;
            }
            uint abstractcs = 0U;
            if (this.dmi_read(22U, ref abstractcs) < 0)
            {
                return -1;
            }
            this.dm.datacount = (int)(abstractcs & 15U);
            this.dm.progbufsize = (int)((abstractcs & 520093696U) >> 24);
            this.info = string.Concat(new string[]
            {
                this.info,
                "datacount = ",
                this.dm.datacount.ToString(),
                ", progbufsize = ",
                this.dm.progbufsize.ToString(),
                "\r\n"
            });
            if (this.riscv_select_current_hart() < 0)
            {
                return -1;
            }
            this.dmi_write(16U, this.set_hartsel(2147483649U, 0U));
            uint st = 0U;
            if (this.dmstatus_read(ref st, true) < 0)
            {
                return -1;
            }
            this.info += "halt hart 0\r\n";
            uint S0 = 0U;
            if (this.register_read_abstract(769U, ref S0) < 0)
            {
                this.info += "fail to read misa";
                return -1;
            }
            this.info = this.info + "misa " + S0.ToString("X") + "\r\n";
            this.start_debug = 0;
            uint spi_version = 0U;
            if (this.flash_read_reg(28U, ref spi_version) < 0)
            {
                return -1;
            }
            this.info = this.info + "spi version = 0x" + spi_version.ToString("X") + "\r\n";
            this.flash_disable_xip();
            this.flash_write_reg(100U, 3870855U);
            if (this.flash_read_id(ref this.FLASH_ID) < 0)
            {
                Console.WriteLine("fail 18");
                return -1;
            }
            this.flash_sr_read(ref this.FLASH_SR);
            return 0;
        }

        // Token: 0x06000122 RID: 290 RVA: 0x0000E194 File Offset: 0x0000C394
        public int examine_test()
        {
            uint dtmcontrol = this.dtmcontrol_scan(0U);
            Console.WriteLine("dtm control = 0x" + dtmcontrol.ToString("X"));
            Console.WriteLine("    dmireset = " + ((dtmcontrol & 65536U) >> 16).ToString("X"));
            Console.WriteLine("    idle = " + ((dtmcontrol & 28672U) >> 12).ToString("X"));
            Console.WriteLine("    dmistate = " + ((dtmcontrol & 3072U) >> 10).ToString("X"));
            Console.WriteLine("    abits = " + ((dtmcontrol & 1008U) >> 4).ToString("X"));
            Console.WriteLine("    ver = " + (dtmcontrol & 15U).ToString("X"));
            this.dm.dtmcs_idle = (int)((dtmcontrol & 28672U) >> 12);
            this.dmi_write(16U, 0U);
            this.dmi_write(16U, 1U);
            this.dmi_write(16U, 134217665U);
            uint dmctrol = 0U;
            if (this.dmi_read(16U, ref dmctrol) < 0)
            {
                Console.WriteLine("Fail 1");
                return -1;
            }
            if ((dmctrol & 1U) == 0U)
            {
                Console.WriteLine("Fail 2");
                return -2;
            }
            uint dmstatus = 0U;
            if (this.dmi_read(17U, ref dmstatus) < 0)
            {
                Console.WriteLine("Fail 3");
                return -1;
            }
            if ((dmstatus & 15U) != 2U && (dmstatus & 15U) != 3U)
            {
                Console.WriteLine("Fail 4 " + dmstatus.ToString("X") + " &ver = " + (dmstatus & 15U).ToString("X"));
                return -2;
            }
            uint hartinfo = 0U;
            if (this.dmi_read(18U, ref hartinfo) < 0)
            {
                Console.WriteLine("Fail 5");
                return -1;
            }
            this.dm.datasize = (byte)(hartinfo & 15U);
            this.dm.dataaccess = (byte)(hartinfo & 1U);
            this.dm.dataaddr = (ushort)(hartinfo & 4095U);
            Console.WriteLine(string.Concat(new string[]
            {
                "datasize = ",
                this.dm.datasize.ToString(),
                ", dataaddr = ",
                this.dm.dataaddr.ToString(),
                ", data access = ",
                this.dm.dataaccess.ToString()
            }));
            if ((dmstatus & 128U) == 0U)
            {
                Console.WriteLine("fail 6");
                return -3;
            }
            if (this.dmi_read(56U, ref this.dm.sbcs) < 0)
            {
                Console.WriteLine("Fail 7");
                return -1;
            }
            Console.WriteLine("sbcs = " + this.dm.sbcs.ToString("X"));
            uint abstractcs = 0U;
            if (this.dmi_read(22U, ref abstractcs) < 0)
            {
                Console.WriteLine("Fail 8");
                return -1;
            }
            this.dm.datacount = (int)(abstractcs & 15U);
            this.dm.progbufsize = (int)((abstractcs & 520093696U) >> 24);
            Console.WriteLine("datacount = " + this.dm.datacount.ToString() + ", progbufsize = " + this.dm.progbufsize.ToString());
            if (this.riscv_select_current_hart() < 0)
            {
                Console.WriteLine("fail 9");
                return -1;
            }
            this.dmi_write(16U, this.set_hartsel(2147483649U, 0U));
            uint st = 0U;
            if (this.dmstatus_read(ref st, true) < 0)
            {
                Console.WriteLine("fail 10");
                return -1;
            }
            Console.WriteLine("dmstatus = " + st.ToString("X"));
            uint S0 = 0U;
            if (this.register_read_abstract(4104U, ref S0) < 0)
            {
                Console.WriteLine("fail 10");
            }
            Console.WriteLine("S0 " + S0.ToString("X"));
            if (this.register_read_abstract(769U, ref S0) < 0)
            {
                Console.WriteLine("fail 11");
            }
            Console.WriteLine("misa " + S0.ToString("X"));
            byte[] sram = new byte[256];
            if (this.read_memory_abstract(2147483648U, 4U, 64U, ref sram) < 0)
            {
                Console.WriteLine("fail 12");
            }
            int timer = Environment.TickCount;
            int num = this.read_memory_progbuf(2147483648U, 4U, 64U, ref sram, 4);
            int timer2 = Environment.TickCount;
            if (num < 0)
            {
                Console.WriteLine("fail 13");
            }
            else
            {
                for (int i = 0; i < 256; i++)
                {
                    Console.Write(sram[i].ToString("X2") + ", ");
                }
                Console.WriteLine(">");
                Console.WriteLine("over take time = " + (timer2 - timer).ToString());
            }
            this.read_memory_progbuf(2147483648U, 4U, 1U, ref sram, 0);
            for (int j = 0; j < 4; j++)
            {
                Console.Write(sram[j].ToString("X2") + ", ");
            }
            Console.WriteLine(">");
            for (int k = 0; k < 256; k++)
            {
                sram[k] = (byte)k;
                Console.Write(k.ToString("X2") + "." + sram[k].ToString("X2") + ", ");
            }
            int num2 = this.write_memory_programbuf(2147483648U, 4U, 64U, sram);
            this.start_debug = 0;
            if (num2 < 0)
            {
                Console.WriteLine("fail 15");
            }
            if (this.read_memory_progbuf(2147483648U, 4U, 64U, ref sram, 4) < 0)
            {
                Console.WriteLine("fail 13");
            }
            else
            {
                for (int l = 0; l < 256; l++)
                {
                    Console.Write(l.ToString("X2") + "." + sram[l].ToString("X2") + ", ");
                }
                Console.WriteLine(">");
            }
            int num3 = this.write_memory_programbuf(2147483776U, 1U, 16U, sram);
            if (num3 < 0)
            {
                Console.WriteLine("fail 15");
            }
            this.read_memory_progbuf(2147483776U, 1U, 16U, ref sram, 1);
            if (num3 < 0)
            {
                Console.WriteLine("fail 16");
            }
            else
            {
                for (int m = 0; m < 16; m++)
                {
                    Console.Write(m.ToString("X2") + "." + sram[m].ToString("X2") + ", ");
                }
                Console.WriteLine(">");
            }
            this.start_debug = 0;
            uint spi_version = 0U;
            if (this.flash_read_reg(28U, ref spi_version) < 0)
            {
                Console.WriteLine("fail 17");
            }
            else
            {
                Console.WriteLine("spi version = 0x" + spi_version.ToString("X"));
            }
            this.flash_disable_xip();
            if (this.flash_read_id(ref this.FLASH_ID) < 0)
            {
                Console.WriteLine("fail 18");
            }
            else
            {
                Console.WriteLine("FLASH ID = " + this.FLASH_ID.ToString("X"));
            }
            this.flash_sr_read(ref this.FLASH_SR);
            this.flash_sr_protect(false);
            this.flash_chip_erase();
            this.flash_disable_xip();
            for (int n = 0; n < 16384; n++)
            {
                this.program_buff[n] = (((n & 1) == 0) ? 170 : 85);
            }
            if (this.flash_program(0U, 16384U, true) < 0)
            {
                Console.WriteLine("fail 23, write flash fail");
            }
            if (this.flash_read(0U, 4096U) < 0)
            {
                Console.WriteLine("fail 22, read flash fail");
            }
            else
            {
                for (int i2 = 0; i2 < 256; i2 += 16)
                {
                    Console.Write("\r\n");
                    for (int k2 = 0; k2 < 16; k2++)
                    {
                        Console.Write("0x" + this.flash_hex[i2 + k2].ToString("X2") + ", ");
                    }
                    Console.Write("\r\n");
                }
            }
            this.flash_disable_xip();
            this.flash_sr_protect(true);
            this.dmi_write(16U, this.set_hartsel(3U, 0U));
            this.dmi_write(16U, this.set_hartsel(1073741825U, 0U));
            return 0;
        }

        // Token: 0x06000123 RID: 291 RVA: 0x0000E9A3 File Offset: 0x0000CBA3
        public uint get_flash_id()
        {
            return this.FLASH_ID;
        }

        // Token: 0x06000124 RID: 292 RVA: 0x0000E9AC File Offset: 0x0000CBAC
        public byte flash_command(riscv.FlashCmdType type)
        {
            byte cmd = 0;
            if (riscv.FlashCmdType.RD_ID == type)
            {
                return 159;
            }
            if (this.FLASH_ID == 1261768U || this.FLASH_ID == 1269893U || this.FLASH_ID == 1258078U || this.FLASH_ID == 1269854U || this.FLASH_ID == 1261600U || this.FLASH_ID == 1269939U)
            {
                switch (type)
                {
                case riscv.FlashCmdType.WR_EN:
                    cmd = 6;
                    goto IL_0212;
                case riscv.FlashCmdType.WR_DIS:
                    cmd = 4;
                    goto IL_0212;
                case riscv.FlashCmdType.WR_SR_EN:
                    cmd = 80;
                    goto IL_0212;
                case riscv.FlashCmdType.RD_SR_1:
                    cmd = 5;
                    goto IL_0212;
                case riscv.FlashCmdType.RD_SR_2:
                    cmd = 53;
                    goto IL_0212;
                case riscv.FlashCmdType.RD_SR_3:
                case riscv.FlashCmdType.WR_SR_1:
                case riscv.FlashCmdType.WR_SR_2:
                case riscv.FlashCmdType.WR_SR_3:
                    break;
                case riscv.FlashCmdType.WR_SR_12:
                    cmd = 1;
                    goto IL_0212;
                default:
                    switch (type)
                    {
                    case riscv.FlashCmdType.PAGE_PROGRAM:
                        cmd = 2;
                        goto IL_0212;
                    case riscv.FlashCmdType.QUAD_PAGE_PROGRAM:
                    case riscv.FlashCmdType.FAST_PAGE_PROGRAM:
                    case riscv.FlashCmdType.BLOCK_ERASE_32K:
                        break;
                    case riscv.FlashCmdType.SECTOR_ERASE:
                        cmd = 32;
                        goto IL_0212;
                    case riscv.FlashCmdType.BLOCK_ERASE_64K:
                        cmd = 216;
                        goto IL_0212;
                    case riscv.FlashCmdType.CHIP_ERASE:
                        cmd = 199;
                        goto IL_0212;
                    default:
                        if (type == riscv.FlashCmdType.RD_ID)
                        {
                            cmd = 159;
                            goto IL_0212;
                        }
                        break;
                    }
                    break;
                }
                Console.WriteLine("!!!! please add cmd");
            }
            else
            {
                switch (type)
                {
                case riscv.FlashCmdType.WR_EN:
                    cmd = this.flash_cfg.cmd_wr_en;
                    goto IL_0212;
                case riscv.FlashCmdType.WR_DIS:
                    cmd = this.flash_cfg.cmd_wr_dis;
                    goto IL_0212;
                case riscv.FlashCmdType.WR_SR_EN:
                    cmd = this.flash_cfg.cmd_wr_sr_en;
                    goto IL_0212;
                case riscv.FlashCmdType.RD_SR_1:
                    cmd = this.flash_cfg.cmd_rd_sr;
                    goto IL_0212;
                case riscv.FlashCmdType.RD_SR_2:
                    cmd = 53;
                    goto IL_0212;
                case riscv.FlashCmdType.RD_SR_3:
                case riscv.FlashCmdType.WR_SR_1:
                case riscv.FlashCmdType.WR_SR_2:
                case riscv.FlashCmdType.WR_SR_3:
                    break;
                case riscv.FlashCmdType.WR_SR_12:
                    cmd = this.flash_cfg.cmd_wr_sr;
                    goto IL_0212;
                default:
                    switch (type)
                    {
                    case riscv.FlashCmdType.PAGE_PROGRAM:
                        cmd = this.flash_cfg.cmd_page_program;
                        goto IL_0212;
                    case riscv.FlashCmdType.QUAD_PAGE_PROGRAM:
                    case riscv.FlashCmdType.FAST_PAGE_PROGRAM:
                    case riscv.FlashCmdType.BLOCK_ERASE_32K:
                        break;
                    case riscv.FlashCmdType.SECTOR_ERASE:
                        cmd = this.flash_cfg.cmd_sector_erase;
                        goto IL_0212;
                    case riscv.FlashCmdType.BLOCK_ERASE_64K:
                        cmd = 216;
                        goto IL_0212;
                    case riscv.FlashCmdType.CHIP_ERASE:
                        cmd = this.flash_cfg.cmd_chip_erase;
                        goto IL_0212;
                    default:
                        if (type == riscv.FlashCmdType.RD_ID)
                        {
                            cmd = 159;
                            goto IL_0212;
                        }
                        break;
                    }
                    break;
                }
                Console.WriteLine("!!!! please add cmd");
            }
            IL_0212:
            Console.WriteLine(type.ToString() + " = " + cmd.ToString("X"));
            return cmd;
        }

        // Token: 0x06000125 RID: 293 RVA: 0x0000EBF4 File Offset: 0x0000CDF4
        public int flash_read_reg(uint address, ref uint value)
        {
            byte[] buf = new byte[4];
            int result = this.read_memory_progbuf(address | 268451840U, 4U, 1U, ref buf, 0);
            if (result < 0)
            {
                return -1;
            }
            value = 0U;
            for (int i = 0; i < 4; i++)
            {
                value |= (uint)((uint)buf[i] << i * 8);
            }
            return result;
        }

        // Token: 0x06000126 RID: 294 RVA: 0x0000EC44 File Offset: 0x0000CE44
        public int flash_write_reg(uint address, uint value)
        {
            byte[] buf = new byte[4];
            for (int i = 0; i < 4; i++)
            {
                buf[i] = (byte)(value >> i * 8);
            }
            return this.write_memory_programbuf(address | 268451840U, 4U, 1U, buf);
        }

        // Token: 0x06000127 RID: 295 RVA: 0x0000EC80 File Offset: 0x0000CE80
        public int flash_disable_xip()
        {
            uint fctrl = 0U;
            if (this.flash_read_reg(96U, ref fctrl) < 0)
            {
                return -2;
            }
            return this.flash_write_reg(96U, fctrl & 4294967294U);
        }

        // Token: 0x06000128 RID: 296 RVA: 0x0000ECAC File Offset: 0x0000CEAC
        public int flash_enable_xip()
        {
            uint fctrl = 0U;
            if (this.flash_read_reg(96U, ref fctrl) < 0)
            {
                return -2;
            }
            return this.flash_write_reg(96U, fctrl | 1U);
        }

        // Token: 0x06000129 RID: 297 RVA: 0x0000ECD8 File Offset: 0x0000CED8
        public int flash_set_dir(bool dir)
        {
            uint fmt = 0U;
            uint value = 0U;
            if (dir)
            {
                value = 1U;
            }
            if (this.flash_read_reg(64U, ref fmt) < 0)
            {
                return -2;
            }
            return this.flash_write_reg(64U, (fmt & 4294967287U) | (value << 3));
        }

        // Token: 0x0600012A RID: 298 RVA: 0x0000ED10 File Offset: 0x0000CF10
        public int flash_txwm_wait()
        {
            int time = Environment.TickCount;
            for (;;)
            {
                uint ip = 0U;
                if (this.flash_read_reg(116U, ref ip) < 0)
                {
                    break;
                }
                if ((ip & 1U) == 1U)
                {
                    return 0;
                }
                if (Math.Abs(Environment.TickCount - time) > 1000)
                {
                    goto Block_3;
                }
            }
            return -1;
            Block_3:
            Console.WriteLine("wait tx wm timeout!!!");
            return -1;
        }

        // Token: 0x0600012B RID: 299 RVA: 0x0000ED5C File Offset: 0x0000CF5C
        public int flash_tx(byte value)
        {
            int time = Environment.TickCount;
            for (;;)
            {
                uint status = 0U;
                if (this.flash_read_reg(124U, ref status) < 0)
                {
                    break;
                }
                if ((status & 16U) == 0U)
                {
                    goto IL_003C;
                }
                if (Math.Abs(Environment.TickCount - time) > 1000)
                {
                    goto Block_3;
                }
            }
            return -1;
            Block_3:
            Console.WriteLine("tx fifo full timeout!!!");
            return -1;
            IL_003C:
            return this.flash_write_reg(72U, (uint)value);
        }

        // Token: 0x0600012C RID: 300 RVA: 0x0000EDB0 File Offset: 0x0000CFB0
        public int flash_rx(ref byte value)
        {
            int time = Environment.TickCount;
            for (;;)
            {
                uint status = 0U;
                if (this.flash_read_reg(124U, ref status) < 0)
                {
                    break;
                }
                if ((status & 32U) == 0U)
                {
                    goto IL_003C;
                }
                if (Math.Abs(Environment.TickCount - time) > 1000)
                {
                    goto Block_3;
                }
            }
            return -1;
            Block_3:
            Console.WriteLine("rx fifo empty timeout!!!");
            return -1;
            IL_003C:
            uint value2 = 0U;
            if (this.flash_read_reg(76U, ref value2) < 0)
            {
                return -1;
            }
            value = (byte)value2;
            return 0;
        }

        // Token: 0x0600012D RID: 301 RVA: 0x0000EE0F File Offset: 0x0000D00F
        public int flash_cs_hold()
        {
            if (this.flash_write_reg(24U, 2U) < 0)
            {
                return -2;
            }
            return 0;
        }

        // Token: 0x0600012E RID: 302 RVA: 0x0000EE21 File Offset: 0x0000D021
        public int flash_cs_release()
        {
            if (this.flash_write_reg(24U, 0U) < 0)
            {
                return -2;
            }
            return 0;
        }

        // Token: 0x0600012F RID: 303 RVA: 0x0000EE34 File Offset: 0x0000D034
        public int flash_wait_idle(int timeout)
        {
            byte tmp = 0;
            this.flash_set_dir(false);
            if (this.flash_write_reg(24U, 2U) < 0)
            {
                return -2;
            }
            int time = Environment.TickCount;
            this.flash_tx(this.flash_command(riscv.FlashCmdType.RD_SR_1));
            if (this.flash_rx(ref tmp) < 0)
            {
                return -1;
            }
            for (;;)
            {
                this.flash_tx(0);
                if (this.flash_rx(ref tmp) < 0)
                {
                    break;
                }
                if ((tmp & 1) == 0)
                {
                    goto Block_4;
                }
                if (Math.Abs(Environment.TickCount - time) >= timeout)
                {
                    return -1;
                }
            }
            return -1;
            Block_4:
            if (this.flash_write_reg(24U, 0U) < 0)
            {
                return -2;
            }
            this.flash_set_dir(true);
            return 0;
        }

        // Token: 0x06000130 RID: 304 RVA: 0x0000EEC0 File Offset: 0x0000D0C0
        public int flash_sector_erase(int sector)
        {
            int result = this.flash_tx(this.flash_command(riscv.FlashCmdType.WR_EN));
            if (result < 0)
            {
                return result;
            }
            if (this.flash_txwm_wait() < 0)
            {
                return -1;
            }
            if (this.flash_write_reg(24U, 2U) < 0)
            {
                return -1;
            }
            result = this.flash_tx(this.flash_command(riscv.FlashCmdType.SECTOR_ERASE));
            uint address = (uint)(4096L * (long)sector);
            result = this.flash_tx((byte)(address >> 16));
            result = this.flash_tx((byte)(address >> 8));
            result = this.flash_tx((byte)address);
            if (this.flash_txwm_wait() < 0)
            {
                return -1;
            }
            if (this.flash_write_reg(24U, 0U) < 0)
            {
                return -1;
            }
            return this.flash_wait_idle(1000);
        }

        // Token: 0x06000131 RID: 305 RVA: 0x0000EF5C File Offset: 0x0000D15C
        public int flash_block64_erase(int block)
        {
            int result = this.flash_tx(this.flash_command(riscv.FlashCmdType.WR_EN));
            if (result < 0)
            {
                return result;
            }
            if (this.flash_txwm_wait() < 0)
            {
                return -1;
            }
            if (this.flash_write_reg(24U, 2U) < 0)
            {
                return -1;
            }
            result = this.flash_tx(this.flash_command(riscv.FlashCmdType.BLOCK_ERASE_64K));
            uint address = (uint)(65536L * (long)block);
            result = this.flash_tx((byte)(address >> 16));
            result = this.flash_tx((byte)(address >> 8));
            result = this.flash_tx((byte)address);
            if (this.flash_txwm_wait() < 0)
            {
                return -1;
            }
            if (this.flash_write_reg(24U, 0U) < 0)
            {
                return -1;
            }
            return this.flash_wait_idle(3000);
        }

        // Token: 0x06000132 RID: 306 RVA: 0x0000EFF8 File Offset: 0x0000D1F8
        public int flash_chip_erase()
        {
            int result = this.flash_tx(this.flash_command(riscv.FlashCmdType.WR_EN));
            if (result < 0)
            {
                return result;
            }
            if (this.flash_txwm_wait() < 0)
            {
                return -1;
            }
            if (this.flash_write_reg(24U, 2U) < 0)
            {
                return -1;
            }
            result = this.flash_tx(this.flash_command(riscv.FlashCmdType.CHIP_ERASE));
            if (this.flash_txwm_wait() < 0)
            {
                return -1;
            }
            if (this.flash_write_reg(24U, 0U) < 0)
            {
                return -1;
            }
            return this.flash_wait_idle(3000);
        }

        // Token: 0x06000133 RID: 307 RVA: 0x0000F06C File Offset: 0x0000D26C
        public int flash_erase(int first, int last, bool all)
        {
            int result = 0;
            if (all)
            {
                return this.flash_chip_erase();
            }
            for (int i = first; i <= last; i++)
            {
                result = this.flash_block64_erase(i);
                if (result < 0)
                {
                    return -2;
                }
            }
            return result;
        }

        // Token: 0x06000134 RID: 308 RVA: 0x0000F0A4 File Offset: 0x0000D2A4
        public int flash_read_sr_1(ref byte value)
        {
            int result = 0;
            this.flash_txwm_wait();
            this.flash_set_dir(false);
            if (this.flash_write_reg(24U, 2U) < 0)
            {
                return -2;
            }
            this.flash_tx(this.flash_command(riscv.FlashCmdType.RD_SR_1));
            byte tmp = 0;
            if (this.flash_rx(ref tmp) < 0)
            {
                return -1;
            }
            this.flash_tx(0);
            if (this.flash_rx(ref tmp) < 0)
            {
                return -1;
            }
            value = tmp;
            if (this.flash_write_reg(24U, 0U) < 0)
            {
                return -2;
            }
            this.flash_set_dir(true);
            return result;
        }

        // Token: 0x06000135 RID: 309 RVA: 0x0000F120 File Offset: 0x0000D320
        public int flash_read_sr_2(ref byte value)
        {
            int result = 0;
            this.flash_txwm_wait();
            this.flash_set_dir(false);
            if (this.flash_write_reg(24U, 2U) < 0)
            {
                return -2;
            }
            this.flash_tx(this.flash_command(riscv.FlashCmdType.RD_SR_2));
            byte tmp = 0;
            if (this.flash_rx(ref tmp) < 0)
            {
                return -1;
            }
            this.flash_tx(0);
            if (this.flash_rx(ref tmp) < 0)
            {
                return -1;
            }
            value = tmp;
            if (this.flash_write_reg(24U, 0U) < 0)
            {
                return -2;
            }
            this.flash_set_dir(true);
            return result;
        }

        // Token: 0x06000136 RID: 310 RVA: 0x0000F19C File Offset: 0x0000D39C
        public int flash_sr_read(ref ushort sr)
        {
            int result = 0;
            byte tmp = 0;
            if (this.flash_read_sr_1(ref tmp) < 0)
            {
                return -1;
            }
            sr = (ushort)tmp;
            if (this.flash_read_sr_2(ref tmp) < 0)
            {
                return -1;
            }
            sr |= (ushort)(tmp << 8);
            Console.WriteLine("SR = " + sr.ToString("X4"));
            return result;
        }

        // Token: 0x06000137 RID: 311 RVA: 0x0000F1F0 File Offset: 0x0000D3F0
        public int flash_sr_protect(bool en)
        {
            int result = this.flash_tx(this.flash_command(riscv.FlashCmdType.WR_EN));
            result = this.flash_tx(this.flash_command(riscv.FlashCmdType.WR_SR_EN));
            if (result < 0)
            {
                return result;
            }
            if (this.flash_write_reg(24U, 2U) < 0)
            {
                return -2;
            }
            result = this.flash_tx(this.flash_command(riscv.FlashCmdType.WR_SR_12));
            if (en)
            {
                this.flash_tx(124);
            }
            else
            {
                this.flash_tx(0);
            }
            if (this.FLASH_ID == 1261768U || this.FLASH_ID == 1269893U || this.FLASH_ID == 1269854U || this.FLASH_ID == 1261600U || this.FLASH_ID == 1269939U)
            {
                if (en)
                {
                    this.flash_tx((byte)(this.FLASH_SR >> 8));
                }
                else
                {
                    this.flash_tx(0);
                }
            }
            else if (this.flash_cfg.flash_sr_bytes > 1U)
            {
                this.flash_tx((byte)(this.FLASH_SR >> 8));
            }
            if (this.flash_txwm_wait() < 0)
            {
                return -1;
            }
            if (this.flash_write_reg(24U, 0U) < 0)
            {
                return -1;
            }
            return this.flash_wait_idle(1000);
        }

        // Token: 0x06000138 RID: 312 RVA: 0x0000F2FC File Offset: 0x0000D4FC
        public int flash_read_id(ref uint id)
        {
            int result = 0;
            byte tmp = 0;
            this.flash_write_reg(80U, 1U);
            this.flash_txwm_wait();
            this.flash_set_dir(false);
            if (this.flash_write_reg(24U, 2U) < 0)
            {
                return -2;
            }
            this.flash_tx(this.flash_command(riscv.FlashCmdType.RD_ID));
            this.flash_tx(0);
            this.flash_tx(0);
            this.flash_tx(0);
            id = 0U;
            if (this.flash_rx(ref tmp) < 0)
            {
                return -1;
            }
            if (this.flash_rx(ref tmp) < 0)
            {
                return -1;
            }
            id = (uint)tmp;
            if (this.flash_rx(ref tmp) < 0)
            {
                return -1;
            }
            id |= (uint)((uint)tmp << 8);
            if (this.flash_rx(ref tmp) < 0)
            {
                return -1;
            }
            id |= (uint)((uint)tmp << 16);
            if (this.flash_write_reg(24U, 0U) < 0)
            {
                return -2;
            }
            this.flash_set_dir(true);
            Console.WriteLine("id = " + id.ToString("X"));
            return result;
        }

        // Token: 0x06000139 RID: 313 RVA: 0x0000F3DC File Offset: 0x0000D5DC
        public int flash_checksum(uint offset, uint length, bool init, ref uint crc)
        {
            Console.WriteLine("check flash crc: " + offset.ToString("X8") + " to " + (offset + length).ToString("X8"));
            this.flash_write_reg(80U, 0U);
            if (init && this.write_memory_programbuf(2147483648U, 4U, 275U, this.crc_program_tbl) < 0)
            {
                return -1;
            }
            uint[] cur_params = new uint[2];
            int timeout = (int)(20f * (length / 1024f));
            cur_params[0] = offset | 536870912U;
            cur_params[1] = length;
            if (this.run_algorithm(2147483648U, 2, cur_params, timeout, true) < 0)
            {
                return -3;
            }
            return this.register_read_abstract(4106U, ref crc);
        }

        // Token: 0x0600013A RID: 314 RVA: 0x0000F48C File Offset: 0x0000D68C
        public int flash_program(uint offset, uint length, bool init)
        {
            int result = 0;
            Console.WriteLine("program flash: " + offset.ToString("X8") + " to " + (offset + length).ToString("X8"));
            if (init)
            {
                result = this.write_memory_programbuf(2147483648U, 4U, 267U, this.nuclei_program_tbl);
                if (result < 0)
                {
                    return -1;
                }
            }
            if (this.start_debug == 1)
            {
                byte[] tmp = new byte[1088];
                this.read_memory_progbuf(2147483648U, 4U, 272U, ref tmp, 4);
                for (int i = 0; i < 1088; i += 16)
                {
                    Console.Write("read back 0x8000_0000: \r\n");
                    for (int j = 0; j < 16; j++)
                    {
                        Console.Write("0x" + tmp[i + j].ToString("X2") + ", ");
                    }
                    Console.Write("\r\n");
                }
            }
            uint[] cur_params = new uint[6];
            uint cnt = length;
            uint cur_offset = offset;
            uint size = 2048U;
            while (cnt > 0U)
            {
                uint cur_cnt;
                if (cnt > size)
                {
                    cur_cnt = size;
                }
                else
                {
                    cur_cnt = cnt;
                }
                cur_params[0] = 268451840U;
                if (this.FLASH_ID == 1261768U || this.FLASH_ID == 1269893U || this.FLASH_ID == 1258078U || this.FLASH_ID == 1269854U || this.FLASH_ID == 1261600U || this.FLASH_ID == 1269939U)
                {
                    cur_params[1] = 256U;
                }
                else
                {
                    cur_params[1] = this.flash_cfg.flash_page_size;
                }
                cur_params[2] = 2147516416U;
                cur_params[3] = cur_offset | 536870912U;
                cur_params[4] = cur_cnt;
                cur_params[5] = (uint)this.flash_command(riscv.FlashCmdType.PAGE_PROGRAM);
                Console.WriteLine("program [" + cur_params[3].ToString("X") + "], len = " + cur_cnt.ToString());
                byte[] cur_program_buff = new byte[cur_cnt];
                int k = 0;
                while ((long)k < (long)((ulong)cur_cnt))
                {
                    checked
                    {
                        cur_program_buff[k] = this.program_buff[(int)((IntPtr)(unchecked((ulong)cur_offset + (ulong)((long)k))))];
                    }
                    k++;
                }
                result = this.write_memory_programbuf(2147516416U, 4U, cur_cnt / 4U, cur_program_buff);
                if (result < 0)
                {
                    return -2;
                }
                if (this.start_debug == 1)
                {
                    byte[] tmp2 = new byte[cur_cnt];
                    this.read_memory_progbuf(2147516416U, 4U, cur_cnt / 4U, ref tmp2, 4);
                    int l = 0;
                    while ((long)l < (long)((ulong)(cur_cnt / 16U)))
                    {
                        Console.Write("read back 0x8000_0000: \r\n");
                        for (int m = 0; m < 16; m++)
                        {
                            Console.Write("0x" + tmp2[l + m].ToString("X2") + ", ");
                        }
                        Console.Write("\r\n");
                        l += 16;
                    }
                }
                result = this.run_algorithm(2147483648U, 6, cur_params, (int)cur_cnt, true);
                if (result < 0)
                {
                    return -3;
                }
                cnt -= cur_cnt;
                cur_offset += cur_cnt;
            }
            return result;
        }

        // Token: 0x0600013B RID: 315 RVA: 0x0000F75C File Offset: 0x0000D95C
        public int flash_read(uint offset, uint length)
        {
            Console.WriteLine("read flash: " + offset.ToString("X8") + " to " + (offset + length).ToString("X8"));
            byte[] tmp = new byte[length];
            for (uint i = offset; i < offset + length; i += 1U)
            {
                this.flash_hex[(int)i] = byte.MaxValue;
                tmp[(int)(i - offset)] = byte.MaxValue;
            }
            this.flash_enable_xip();
            int result = this.read_memory_progbuf(536870912U + offset, 4U, length / 4U, ref tmp, 4);
            for (uint j = offset; j < offset + length; j += 1U)
            {
                this.flash_hex[(int)j] = tmp[(int)(j - offset)];
            }
            return result;
        }

        // Token: 0x0600013C RID: 316 RVA: 0x0000F805 File Offset: 0x0000DA05
        public int flash_probe()
        {
            return 0;
        }

        // Token: 0x0400012B RID: 299
        public jtag gsv_bus;

        // Token: 0x0400012C RID: 300
        public string info = "";

        // Token: 0x0400012D RID: 301
        public byte[] program_buff = new byte[524288];

        // Token: 0x0400012E RID: 302
        public byte[] flash_hex;

        // Token: 0x0400012F RID: 303
        public flash flash_cfg = new flash();

        // Token: 0x04000130 RID: 304
        public const byte DTMCS = 16;

        // Token: 0x04000131 RID: 305
        public const byte DMI = 17;

        // Token: 0x04000132 RID: 306
        public const byte DMCONTROL = 16;

        // Token: 0x04000133 RID: 307
        public const byte DMSTATUS = 17;

        // Token: 0x04000134 RID: 308
        public const byte DMHARTINFO = 18;

        // Token: 0x04000135 RID: 309
        public const byte DMABSTRACTCS = 22;

        // Token: 0x04000136 RID: 310
        public const byte DMCOMMAND = 23;

        // Token: 0x04000137 RID: 311
        public const byte DMABSTRACTAUTO = 24;

        // Token: 0x04000138 RID: 312
        public const byte DMCONFSTRPTR0 = 25;

        // Token: 0x04000139 RID: 313
        public const byte DMCONFSTRPTR1 = 26;

        // Token: 0x0400013A RID: 314
        public const byte DMCONFSTRPTR2 = 27;

        // Token: 0x0400013B RID: 315
        public const byte DMCONFSTRPTR3 = 28;

        // Token: 0x0400013C RID: 316
        public const byte DMDATA0 = 4;

        // Token: 0x0400013D RID: 317
        public const byte DMDATA11 = 15;

        // Token: 0x0400013E RID: 318
        public const byte DMPROGBUF0 = 32;

        // Token: 0x0400013F RID: 319
        public const byte DMPROGBUF15 = 47;

        // Token: 0x04000140 RID: 320
        public const byte DMAUTHDATA = 48;

        // Token: 0x04000141 RID: 321
        public const byte DMCS2 = 50;

        // Token: 0x04000142 RID: 322
        public const byte DMHALTSUM0 = 64;

        // Token: 0x04000143 RID: 323
        public const byte DMHALTSUM1 = 19;

        // Token: 0x04000144 RID: 324
        public const byte DMHALTSUM2 = 52;

        // Token: 0x04000145 RID: 325
        public const byte DMHALTSUM3 = 53;

        // Token: 0x04000146 RID: 326
        public const byte DMSBCS = 56;

        // Token: 0x04000147 RID: 327
        public const byte DMSBADDRESS0 = 57;

        // Token: 0x04000148 RID: 328
        public const byte DMSBADDRESS1 = 58;

        // Token: 0x04000149 RID: 329
        public const byte DMSBADDRESS2 = 59;

        // Token: 0x0400014A RID: 330
        public const byte DMSBADDRESS3 = 55;

        // Token: 0x0400014B RID: 331
        public const byte DMSBDATA0 = 60;

        // Token: 0x0400014C RID: 332
        public const byte DMSBDATA1 = 61;

        // Token: 0x0400014D RID: 333
        public const byte DMSBDATA2 = 62;

        // Token: 0x0400014E RID: 334
        public const byte DMSBDATA3 = 63;

        // Token: 0x0400014F RID: 335
        public const uint DBG_DCS = 1968U;

        // Token: 0x04000150 RID: 336
        public const uint DBG_DPC = 1969U;

        // Token: 0x04000151 RID: 337
        private riscv.dm_struct dm;

        // Token: 0x04000152 RID: 338
        public int EXECUTE_DELAY = 7;

        // Token: 0x04000153 RID: 339
        public int CMD_TIMEOUT = 2;

        // Token: 0x04000154 RID: 340
        private int batch_size;

        // Token: 0x04000155 RID: 341
        public const uint MATCH_JAL = 111U;

        // Token: 0x04000156 RID: 342
        public const uint MATCH_CSRRSI = 24691U;

        // Token: 0x04000157 RID: 343
        public const uint MATCH_SW = 8227U;

        // Token: 0x04000158 RID: 344
        public const uint MATCH_SD = 12338U;

        // Token: 0x04000159 RID: 345
        public const uint MATCH_SH = 4146U;

        // Token: 0x0400015A RID: 346
        public const uint MATCH_SB = 35U;

        // Token: 0x0400015B RID: 347
        public const uint MATCH_LW = 8195U;

        // Token: 0x0400015C RID: 348
        public const uint MATCH_LD = 12291U;

        // Token: 0x0400015D RID: 349
        public const uint MATCH_LH = 4099U;

        // Token: 0x0400015E RID: 350
        public const uint MATCH_LB = 3U;

        // Token: 0x0400015F RID: 351
        public const uint MATCH_CSRRW = 4211U;

        // Token: 0x04000160 RID: 352
        public const uint MATCH_ADDI = 19U;

        // Token: 0x04000161 RID: 353
        public const uint MATCH_CSRRS = 8307U;

        // Token: 0x04000162 RID: 354
        public const uint MATCH_CSRRCI = 28787U;

        // Token: 0x04000163 RID: 355
        public const uint MATCH_FSW = 8231U;

        // Token: 0x04000164 RID: 356
        public const uint MATCH_FSD = 12327U;

        // Token: 0x04000165 RID: 357
        public const uint MATCH_FLW = 8199U;

        // Token: 0x04000166 RID: 358
        public const uint MATCH_FLD = 12295U;

        // Token: 0x04000167 RID: 359
        public const uint MATCH_FMV_X_W = 3758096467U;

        // Token: 0x04000168 RID: 360
        public const uint MATCH_FMV_X_D = 3791650899U;

        // Token: 0x04000169 RID: 361
        public const uint MATCH_FMV_W_X = 4026531923U;

        // Token: 0x0400016A RID: 362
        public const uint MATCH_FMV_D_X = 4060086355U;

        // Token: 0x0400016B RID: 363
        public const uint MATCH_EBREAK = 1048691U;

        // Token: 0x0400016C RID: 364
        public const uint MATCH_C_EBREAK = 36866U;

        // Token: 0x0400016D RID: 365
        public const uint MATCH_WFI = 273678451U;

        // Token: 0x0400016E RID: 366
        public const uint MATCH_FENCE_I = 4111U;

        // Token: 0x0400016F RID: 367
        public const uint MATCH_LUI = 55U;

        // Token: 0x04000170 RID: 368
        public const uint MATCH_XORI = 16403U;

        // Token: 0x04000171 RID: 369
        public const uint MATCH_SRLI = 20499U;

        // Token: 0x04000172 RID: 370
        public const uint MATCH_FENCE = 15U;

        // Token: 0x04000173 RID: 371
        public const uint MATCH_AUIPC = 23U;

        // Token: 0x04000174 RID: 372
        public const uint MATCH_VSETVLI = 28759U;

        // Token: 0x04000175 RID: 373
        public const uint MATCH_VMV_X_S = 1107304535U;

        // Token: 0x04000176 RID: 374
        public const uint MATCH_VMV_S_X = 1107320919U;

        // Token: 0x04000177 RID: 375
        public const uint MATCH_VSLIDE1DOWN_VX = 1006657623U;

        // Token: 0x04000178 RID: 376
        public riscv.riscv_program program = new riscv.riscv_program();

        // Token: 0x04000179 RID: 377
        private int start_debug;

        // Token: 0x0400017A RID: 378
        public uint FLASH_ID;

        // Token: 0x0400017B RID: 379
        public ushort FLASH_SR;

        // Token: 0x0400017C RID: 380
        private const uint SPI_0_BASE_ADDR = 268451840U;

        // Token: 0x0400017D RID: 381
        private byte[] crc_program_tbl = new byte[]
        {
            179, 5, 181, 0, 147, 7, 240, byte.MaxValue, 23, 7,
            0, 0, 19, 7, 71, 4, 99, 26, 181, 0,
            19, 133, 7, 0, 115, 0, 16, 0, 19, 133,
            7, 0, 103, 128, 0, 0, 3, 70, 5, 0,
            147, 150, 135, 0, 147, 215, 135, 1, 179, 199,
            199, 0, 147, 151, 39, 0, 179, 7, 247, 0,
            131, 167, 7, 0, 19, 5, 21, 0, 179, 199,
            246, 0, 111, 240, 159, 252, 0, 0, 0, 0,
            183, 29, 193, 4, 110, 59, 130, 9, 217, 38,
            67, 13, 220, 118, 4, 19, 107, 107, 197, 23,
            178, 77, 134, 26, 5, 80, 71, 30, 184, 237,
            8, 38, 15, 240, 201, 34, 214, 214, 138, 47,
            97, 203, 75, 43, 100, 155, 12, 53, 211, 134,
            205, 49, 10, 160, 142, 60, 189, 189, 79, 56,
            112, 219, 17, 76, 199, 198, 208, 72, 30, 224,
            147, 69, 169, 253, 82, 65, 172, 173, 21, 95,
            27, 176, 212, 91, 194, 150, 151, 86, 117, 139,
            86, 82, 200, 54, 25, 106, 127, 43, 216, 110,
            166, 13, 155, 99, 17, 16, 90, 103, 20, 64,
            29, 121, 163, 93, 220, 125, 122, 123, 159, 112,
            205, 102, 94, 116, 224, 182, 35, 152, 87, 171,
            226, 156, 142, 141, 161, 145, 57, 144, 96, 149,
            60, 192, 39, 139, 139, 221, 230, 143, 82, 251,
            165, 130, 229, 230, 100, 134, 88, 91, 43, 190,
            239, 70, 234, 186, 54, 96, 169, 183, 129, 125,
            104, 179, 132, 45, 47, 173, 51, 48, 238, 169,
            234, 22, 173, 164, 93, 11, 108, 160, 144, 109,
            50, 212, 39, 112, 243, 208, 254, 86, 176, 221,
            73, 75, 113, 217, 76, 27, 54, 199, 251, 6,
            247, 195, 34, 32, 180, 206, 149, 61, 117, 202,
            40, 128, 58, 242, 159, 157, 251, 246, 70, 187,
            184, 251, 241, 166, 121, byte.MaxValue, 244, 246, 62, 225,
            67, 235, byte.MaxValue, 229, 154, 205, 188, 232, 45, 208,
            125, 236, 119, 112, 134, 52, 192, 109, 71, 48,
            25, 75, 4, 61, 174, 86, 197, 57, 171, 6,
            130, 39, 28, 27, 67, 35, 197, 61, 0, 46,
            114, 32, 193, 42, 207, 157, 142, 18, 120, 128,
            79, 22, 161, 166, 12, 27, 22, 187, 205, 31,
            19, 235, 138, 1, 164, 246, 75, 5, 125, 208,
            8, 8, 202, 205, 201, 12, 7, 171, 151, 120,
            176, 182, 86, 124, 105, 144, 21, 113, 222, 141,
            212, 117, 219, 221, 147, 107, 108, 192, 82, 111,
            181, 230, 17, 98, 2, 251, 208, 102, 191, 70,
            159, 94, 8, 91, 94, 90, 209, 125, 29, 87,
            102, 96, 220, 83, 99, 48, 155, 77, 212, 45,
            90, 73, 13, 11, 25, 68, 186, 22, 216, 64,
            151, 198, 165, 172, 32, 219, 100, 168, 249, 253,
            39, 165, 78, 224, 230, 161, 75, 176, 161, 191,
            252, 173, 96, 187, 37, 139, 35, 182, 146, 150,
            226, 178, 47, 43, 173, 138, 152, 54, 108, 142,
            65, 16, 47, 131, 246, 13, 238, 135, 243, 93,
            169, 153, 68, 64, 104, 157, 157, 102, 43, 144,
            42, 123, 234, 148, 231, 29, 180, 224, 80, 0,
            117, 228, 137, 38, 54, 233, 62, 59, 247, 237,
            59, 107, 176, 243, 140, 118, 113, 247, 85, 80,
            50, 250, 226, 77, 243, 254, 95, 240, 188, 198,
            232, 237, 125, 194, 49, 203, 62, 207, 134, 214,
            byte.MaxValue, 203, 131, 134, 184, 213, 52, 155, 121, 209,
            237, 189, 58, 220, 90, 160, 251, 216, 238, 224,
            12, 105, 89, 253, 205, 109, 128, 219, 142, 96,
            55, 198, 79, 100, 50, 150, 8, 122, 133, 139,
            201, 126, 92, 173, 138, 115, 235, 176, 75, 119,
            86, 13, 4, 79, 225, 16, 197, 75, 56, 54,
            134, 70, 143, 43, 71, 66, 138, 123, 0, 92,
            61, 102, 193, 88, 228, 64, 130, 85, 83, 93,
            67, 81, 158, 59, 29, 37, 41, 38, 220, 33,
            240, 0, 159, 44, 71, 29, 94, 40, 66, 77,
            25, 54, 245, 80, 216, 50, 44, 118, 155, 63,
            155, 107, 90, 59, 38, 214, 21, 3, 145, 203,
            212, 7, 72, 237, 151, 10, byte.MaxValue, 240, 86, 14,
            250, 160, 17, 16, 77, 189, 208, 20, 148, 155,
            147, 25, 35, 134, 82, 29, 14, 86, 47, 241,
            185, 75, 238, 245, 96, 109, 173, 248, 215, 112,
            108, 252, 210, 32, 43, 226, 101, 61, 234, 230,
            188, 27, 169, 235, 11, 6, 104, 239, 182, 187,
            39, 215, 1, 166, 230, 211, 216, 128, 165, 222,
            111, 157, 100, 218, 106, 205, 35, 196, 221, 208,
            226, 192, 4, 246, 161, 205, 179, 235, 96, 201,
            126, 141, 62, 189, 201, 144, byte.MaxValue, 185, 16, 182,
            188, 180, 167, 171, 125, 176, 162, 251, 58, 174,
            21, 230, 251, 170, 204, 192, 184, 167, 123, 221,
            121, 163, 198, 96, 54, 155, 113, 125, 247, 159,
            168, 91, 180, 146, 31, 70, 117, 150, 26, 22,
            50, 136, 173, 11, 243, 140, 116, 45, 176, 129,
            195, 48, 113, 133, 153, 144, 138, 93, 46, 141,
            75, 89, 247, 171, 8, 84, 64, 182, 201, 80,
            69, 230, 142, 78, 242, 251, 79, 74, 43, 221,
            12, 71, 156, 192, 205, 67, 33, 125, 130, 123,
            150, 96, 67, 127, 79, 70, 0, 114, 248, 91,
            193, 118, 253, 11, 134, 104, 74, 22, 71, 108,
            147, 48, 4, 97, 36, 45, 197, 101, 233, 75,
            155, 17, 94, 86, 90, 21, 135, 112, 25, 24,
            48, 109, 216, 28, 53, 61, 159, 2, 130, 32,
            94, 6, 91, 6, 29, 11, 236, 27, 220, 15,
            81, 166, 147, 55, 230, 187, 82, 51, 63, 157,
            17, 62, 136, 128, 208, 58, 141, 208, 151, 36,
            58, 205, 86, 32, 227, 235, 21, 45, 84, 246,
            212, 41, 121, 38, 169, 197, 206, 59, 104, 193,
            23, 29, 43, 204, 160, 0, 234, 200, 165, 80,
            173, 214, 18, 77, 108, 210, 203, 107, 47, 223,
            124, 118, 238, 219, 193, 203, 161, 227, 118, 214,
            96, 231, 175, 240, 35, 234, 24, 237, 226, 238,
            29, 189, 165, 240, 170, 160, 100, 244, 115, 134,
            39, 249, 196, 155, 230, 253, 9, 253, 184, 137,
            190, 224, 121, 141, 103, 198, 58, 128, 208, 219,
            251, 132, 213, 139, 188, 154, 98, 150, 125, 158,
            187, 176, 62, 147, 12, 173, byte.MaxValue, 151, 177, 16,
            176, 175, 6, 13, 113, 171, 223, 43, 50, 166,
            104, 54, 243, 162, 109, 102, 180, 188, 218, 123,
            117, 184, 3, 93, 54, 181, 180, 64, 247, 177
        };

        // Token: 0x0400017E RID: 382
        private byte[] nuclei_program_tbl = new byte[]
        {
            23, 1, 0, 0, 19, 1, 193, 66, 239, 0,
            192, 24, 115, 0, 16, 0, 147, 7, 144, 62,
            147, 135, 247, byte.MaxValue, 99, 150, 7, 0, 19, 5,
            16, 0, 103, 128, 0, 0, 3, 39, 69, 7,
            19, 119, 23, 0, 227, 4, 7, 254, 19, 5,
            0, 0, 103, 128, 0, 0, 19, 118, 22, 0,
            147, 7, 144, 62, 99, 24, 6, 2, 147, 135,
            247, byte.MaxValue, 99, 136, 7, 2, 3, 39, 133, 4,
            227, 74, 7, 254, 111, 0, 0, 1, 3, 39,
            197, 7, 19, 119, 7, 1, 99, 24, 7, 0,
            35, 36, 181, 4, 19, 5, 0, 0, 103, 128,
            0, 0, 147, 135, 247, byte.MaxValue, 227, 146, 7, 254,
            19, 5, 16, 0, 103, 128, 0, 0, 131, 39,
            5, 4, 19, 1, 193, 254, 35, 38, 129, 0,
            35, 40, 17, 0, 35, 36, 145, 0, 147, 247,
            119, byte.MaxValue, 35, 32, 245, 4, 147, 7, 32, 0,
            19, 134, 5, 0, 35, 32, 177, 0, 35, 44,
            245, 0, 147, 5, 80, 0, 19, 4, 5, 0,
            239, 240, 95, 248, 99, 26, 5, 10, 3, 38,
            1, 0, 147, 7, 144, 62, 19, 119, 22, 0,
            99, 28, 7, 8, 147, 135, 247, byte.MaxValue, 99, 140,
            7, 8, 131, 38, 196, 4, 227, 202, 6, 254,
            111, 0, 64, 1, 131, 38, 196, 7, 147, 246,
            6, 2, 99, 156, 6, 6, 131, 39, 196, 4,
            147, 4, 144, 62, 147, 132, 244, byte.MaxValue, 99, 136,
            4, 6, 147, 5, 0, 0, 19, 5, 4, 0,
            35, 34, 225, 0, 35, 32, 193, 0, 239, 240,
            223, 242, 99, 30, 5, 4, 3, 39, 65, 0,
            3, 38, 1, 0, 147, 6, 144, 62, 99, 4,
            7, 6, 147, 7, 144, 62, 147, 135, 247, byte.MaxValue,
            99, 142, 7, 2, 131, 38, 196, 7, 147, 246,
            6, 2, 227, 152, 6, 254, 131, 39, 196, 4,
            147, 247, 247, 15, 147, 247, 23, 0, 227, 150,
            7, 250, 35, 44, 4, 0, 131, 39, 4, 4,
            147, 231, 135, 0, 35, 32, 244, 4, 111, 0,
            0, 1, 147, 135, 247, byte.MaxValue, 227, 158, 7, 246,
            19, 5, 16, 0, 131, 32, 1, 1, 3, 36,
            193, 0, 131, 36, 129, 0, 19, 1, 65, 1,
            103, 128, 0, 0, 131, 39, 196, 4, 227, 222,
            7, 250, 147, 134, 246, byte.MaxValue, 227, 154, 6, 254,
            111, 240, 159, 253, 19, 1, 193, 252, 35, 44,
            241, 0, 131, 39, 197, 1, 35, 38, 129, 2,
            35, 36, 145, 2, 35, 40, 17, 2, 19, 4,
            5, 0, 35, 42, 177, 0, 35, 40, 193, 0,
            35, 34, 209, 0, 35, 38, 225, 0, 35, 32,
            241, 0, 239, 240, 223, 228, 147, 4, 5, 0,
            99, 20, 5, 6, 131, 39, 1, 0, 55, 7,
            1, 0, 19, 7, 7, 16, 179, 183, 231, 0,
            147, 199, 23, 0, 35, 32, 241, 0, 131, 39,
            4, 6, 131, 37, 1, 0, 19, 5, 4, 0,
            147, 247, 231, byte.MaxValue, 35, 32, 244, 6, 239, 240,
            95, 232, 147, 4, 5, 0, 99, 18, 5, 2,
            131, 39, 65, 1, 3, 39, 65, 0, 147, 135,
            247, byte.MaxValue, 179, 247, 231, 0, 3, 71, 129, 1,
            35, 46, 225, 0, 3, 39, 193, 0, 99, 20,
            7, 2, 131, 39, 4, 6, 147, 231, 23, 0,
            35, 32, 244, 6, 131, 32, 1, 3, 3, 36,
            193, 2, 19, 133, 4, 0, 131, 36, 129, 2,
            19, 1, 65, 3, 103, 128, 0, 0, 131, 38,
            193, 0, 3, 39, 193, 0, 35, 36, 209, 0,
            131, 38, 65, 1, 51, 7, 247, 0, 99, 246,
            230, 0, 179, 135, 246, 64, 35, 36, 241, 0,
            3, 38, 1, 0, 147, 5, 96, 0, 19, 5,
            4, 0, 239, 240, 31, 220, 99, 30, 5, 14,
            19, 5, 4, 0, 239, 240, 223, 216, 99, 24,
            5, 14, 3, 38, 1, 0, 131, 37, 193, 1,
            147, 7, 32, 0, 35, 44, 244, 0, 19, 5,
            4, 0, 239, 240, 159, 217, 99, 26, 5, 12,
            131, 39, 129, 1, 147, 247, 7, 16, 99, 152,
            7, 10, 131, 39, 65, 0, 3, 38, 1, 0,
            19, 5, 4, 0, 147, 213, 7, 1, 147, 245,
            245, 15, 239, 240, 31, 215, 99, 22, 5, 10,
            131, 39, 65, 0, 3, 38, 1, 0, 19, 5,
            4, 0, 147, 213, 135, 0, 147, 245, 245, 15,
            239, 240, 95, 213, 99, 24, 5, 8, 3, 38,
            1, 0, 131, 69, 65, 0, 19, 5, 4, 0,
            239, 240, 31, 212, 99, 30, 5, 6, 131, 39,
            1, 1, 3, 39, 129, 0, 51, 7, 247, 0,
            99, 26, 247, 6, 19, 5, 4, 0, 239, 240,
            223, 207, 99, 16, 5, 6, 131, 37, 1, 0,
            35, 44, 4, 0, 19, 5, 4, 0, 239, 240,
            159, 213, 99, 22, 5, 4, 3, 39, 129, 0,
            131, 39, 1, 1, 179, 135, 231, 0, 35, 40,
            241, 0, 131, 39, 65, 0, 179, 135, 231, 0,
            35, 34, 241, 0, 131, 39, 193, 0, 179, 135,
            231, 64, 35, 38, 241, 0, 147, 7, 0, 0,
            111, 240, 95, 236, 131, 39, 65, 0, 3, 38,
            1, 0, 19, 5, 4, 0, 147, 213, 135, 1,
            239, 240, 159, 204, 227, 0, 5, 244, 147, 4,
            5, 0, 111, 240, 223, 234, 131, 197, 7, 0,
            3, 38, 1, 0, 19, 5, 4, 0, 35, 34,
            225, 2, 35, 32, 241, 2, 239, 240, 95, 202,
            131, 39, 1, 2, 3, 39, 65, 2, 147, 135,
            23, 0, 227, 4, 5, 246, 111, 240, 31, 253,
            9, 83, 103, 8, 9, 83, 103, 8, 9, 83,
            103, 8, 9, 83, 103, 8, 9, 83, 103, 8,
            9, 83, 103, 8, 9, 83, 103, 8, 9, 83,
            103, 8, 9, 83, 103, 8, 9, 83, 103, 8,
            9, 83, 103, 8, 9, 83, 103, 8, 9, 83,
            103, 8, 9, 83, 103, 8, 9, 83, 103, 8,
            9, 83, 103, 8, 9, 83, 103, 8, 9, 83,
            103, 8, 9, 83, 103, 8, 9, 83, 103, 8,
            9, 83, 103, 8, 9, 83, 103, 8, 9, 83,
            103, 8, 9, 83, 103, 8, 9, 83, 103, 8,
            9, 83, 103, 8, 9, 83, 103, 8, 9, 83,
            103, 8, 9, 83, 103, 8, 9, 83, 103, 8,
            9, 83, 103, 8, 9, 83, 103, 8
        };

        // Token: 0x02000019 RID: 25
        public enum dtmcs_bits
        {
            // Token: 0x040001D2 RID: 466
            DTMCS_RESET = 65536,
            // Token: 0x040001D3 RID: 467
            DTMCS_IDLE = 28672,
            // Token: 0x040001D4 RID: 468
            DTMCS_STATE = 3072,
            // Token: 0x040001D5 RID: 469
            DTMCS_ADDR = 1008,
            // Token: 0x040001D6 RID: 470
            DTMCS_VER = 15
        }

        // Token: 0x0200001A RID: 26
        public enum dmi_bits : long
        {
            // Token: 0x040001D8 RID: 472
            DMI_OP = 3L,
            // Token: 0x040001D9 RID: 473
            DMI_DATA = 17179869180L,
            // Token: 0x040001DA RID: 474
            DMI_ADDR = 2181843386368L
        }

        // Token: 0x0200001B RID: 27
        public enum DMI_OPS
        {
            // Token: 0x040001DC RID: 476
            DMI_OP_NOP,
            // Token: 0x040001DD RID: 477
            DMI_OP_READ,
            // Token: 0x040001DE RID: 478
            DMI_OP_WRITE
        }

        // Token: 0x0200001C RID: 28
        public enum DMI_STATUS
        {
            // Token: 0x040001E0 RID: 480
            DMI_ST_SUCCESS,
            // Token: 0x040001E1 RID: 481
            DMI_ST_FAILED = 2,
            // Token: 0x040001E2 RID: 482
            DMI_ST_BUSY
        }

        // Token: 0x0200001D RID: 29
        public enum dmcontrol_bits : uint
        {
            // Token: 0x040001E4 RID: 484
            DMCONTROL_HALTREQ = 2147483648U,
            // Token: 0x040001E5 RID: 485
            DMCONTROL_RESUMEREQ = 1073741824U,
            // Token: 0x040001E6 RID: 486
            DMCONTROL_HARTRESET = 536870912U,
            // Token: 0x040001E7 RID: 487
            DMCONTROL_ACKHAVERESET = 268435456U,
            // Token: 0x040001E8 RID: 488
            DMCONTROL_HASEL = 67108864U,
            // Token: 0x040001E9 RID: 489
            DMCONTROL_HARTSELLO = 67043328U,
            // Token: 0x040001EA RID: 490
            DMCONTROL_HARTSELHI = 65472U,
            // Token: 0x040001EB RID: 491
            DMCONTROL_SETRESETHALTREQ = 8U,
            // Token: 0x040001EC RID: 492
            DMCONTROL_CLRRESETHALTREQ = 4U,
            // Token: 0x040001ED RID: 493
            DMCONTROL_NDMRESET = 2U,
            // Token: 0x040001EE RID: 494
            DMCONTROL_DMACTIVE = 1U
        }

        // Token: 0x0200001E RID: 30
        public enum dmstatus_bits
        {
            // Token: 0x040001F0 RID: 496
            DMSTATUS_IMPEBREAK = 4194304,
            // Token: 0x040001F1 RID: 497
            DMSTATUS_ALLHAVERESET = 524288,
            // Token: 0x040001F2 RID: 498
            DMSTATUS_ANYHAVERESET = 262144,
            // Token: 0x040001F3 RID: 499
            DMSTATUS_ALLRESUMEACK = 131072,
            // Token: 0x040001F4 RID: 500
            DMSTATUS_ANYRESUMEACK = 65536,
            // Token: 0x040001F5 RID: 501
            DMSTATUS_ALLNONEXISTENT = 32768,
            // Token: 0x040001F6 RID: 502
            DMSTATUS_ANYNONEXISTENT = 16384,
            // Token: 0x040001F7 RID: 503
            DMSTATUS_ALLUNVAIL = 8192,
            // Token: 0x040001F8 RID: 504
            DMSTATUS_ANYUNVAIL = 4096,
            // Token: 0x040001F9 RID: 505
            DMSTATUS_ALLRUNNING = 2048,
            // Token: 0x040001FA RID: 506
            DMSTATUS_ANYRUNNING = 1024,
            // Token: 0x040001FB RID: 507
            DMSTATUS_ALLHALTED = 512,
            // Token: 0x040001FC RID: 508
            DMSTATUS_ANYHALTED = 256,
            // Token: 0x040001FD RID: 509
            DMSTATUS_AUTHENTICATED = 128,
            // Token: 0x040001FE RID: 510
            DMSTATUS_AUTHBUSY = 64,
            // Token: 0x040001FF RID: 511
            DMSTATUS_HASRESETHALTREQ = 32,
            // Token: 0x04000200 RID: 512
            DMSTATUS_CONFSTRPTRVALID = 16,
            // Token: 0x04000201 RID: 513
            DMSTATUS_VERSION = 15
        }

        // Token: 0x0200001F RID: 31
        public enum dmhartinfo_bits
        {
            // Token: 0x04000203 RID: 515
            DMHARTINFO_NSCRATCH = 15728640,
            // Token: 0x04000204 RID: 516
            DMHARTINFO_DATAACCESS = 65536,
            // Token: 0x04000205 RID: 517
            DMHARTINFO_DATASIZE = 61440,
            // Token: 0x04000206 RID: 518
            DMHARTINFO_DATAADDR = 4095
        }

        // Token: 0x02000020 RID: 32
        public enum dmabstractcs_bits
        {
            // Token: 0x04000208 RID: 520
            DMABSTRACTCS_PROGBUFSIZE = 520093696,
            // Token: 0x04000209 RID: 521
            DMABSTRACTCS_BUSY = 4096,
            // Token: 0x0400020A RID: 522
            DMABSTRACTCS_RELAXEDPRIV = 2048,
            // Token: 0x0400020B RID: 523
            DMABSTRACTCS_CMDERR = 1792,
            // Token: 0x0400020C RID: 524
            DMABSTRACTCS_DATACOUNT = 15
        }

        // Token: 0x02000021 RID: 33
        public enum dmcmmand_bits
        {
            // Token: 0x0400020E RID: 526
            DMCOMMAND_TYPE = -16777216,
            // Token: 0x0400020F RID: 527
            DMCOMMAND_CTRL = 16777215
        }

        // Token: 0x02000022 RID: 34
        public enum dmabstractauto_bits
        {
            // Token: 0x04000211 RID: 529
            DMABSTRACTAUTO_AUTOEXECPROGBUF = -65536,
            // Token: 0x04000212 RID: 530
            DMABSTRACTAUTO_AUTOEXECDATA = 4095
        }

        // Token: 0x02000023 RID: 35
        public enum ac_regs_cmd
        {
            // Token: 0x04000214 RID: 532
            AC_REGS_CMDTYPE = -16777216,
            // Token: 0x04000215 RID: 533
            AC_REGS_AARSIZE = 7340032,
            // Token: 0x04000216 RID: 534
            AC_REGS_AARPOSTINCREAMENT = 524288,
            // Token: 0x04000217 RID: 535
            AC_REGS_POSTEXEC = 262144,
            // Token: 0x04000218 RID: 536
            AC_REGS_TRANSFER = 131072,
            // Token: 0x04000219 RID: 537
            AC_REGS_WRITE = 65536,
            // Token: 0x0400021A RID: 538
            AC_REGS_OFFSET = 65535
        }

        // Token: 0x02000024 RID: 36
        public enum ac_memory_cmd
        {
            // Token: 0x0400021C RID: 540
            AC_MEMS_CMDTYPE = -16777216,
            // Token: 0x0400021D RID: 541
            AC_MEMS_AAMVIRTUAL = 8388608,
            // Token: 0x0400021E RID: 542
            AC_MEMS_AARSIZE = 7340032,
            // Token: 0x0400021F RID: 543
            AC_MEMS_AARPOSTINCREAMENT = 524288,
            // Token: 0x04000220 RID: 544
            AC_MEMS_WRITE = 65536,
            // Token: 0x04000221 RID: 545
            AC_MEMS_SPECIFIC = 49152
        }

        // Token: 0x02000025 RID: 37
        public enum dmsbcs_bits
        {
            // Token: 0x04000223 RID: 547
            DMSBCS_SBVERSION = -536870912,
            // Token: 0x04000224 RID: 548
            DMSBCS_SBBUSYERROR = 4194304,
            // Token: 0x04000225 RID: 549
            DMSBCS_SBBUSY = 2097152,
            // Token: 0x04000226 RID: 550
            DMSBCS_SBREADONADDR = 1048576,
            // Token: 0x04000227 RID: 551
            DMSBCS_SBACCESS = 917504,
            // Token: 0x04000228 RID: 552
            DMSBCS_SBAUTOINCREMENT = 65536,
            // Token: 0x04000229 RID: 553
            DMSBCS_SBREADONDATA = 32768,
            // Token: 0x0400022A RID: 554
            DMSBCS_SBERROR = 28672,
            // Token: 0x0400022B RID: 555
            DMSBCS_SBASIZE = 4064,
            // Token: 0x0400022C RID: 556
            DMSBCS_SBACCESS128 = 16,
            // Token: 0x0400022D RID: 557
            DMSBCS_SBACCESS64 = 8,
            // Token: 0x0400022E RID: 558
            DMSBCS_SBACCESS32 = 4,
            // Token: 0x0400022F RID: 559
            DMSBCS_SBACCESS16 = 2,
            // Token: 0x04000230 RID: 560
            DMSBCS_SBACCESS8 = 1
        }

        // Token: 0x02000026 RID: 38
        public enum CSRs
        {
            // Token: 0x04000232 RID: 562
            CSR_MSTATUS = 768,
            // Token: 0x04000233 RID: 563
            CSR_MISA,
            // Token: 0x04000234 RID: 564
            CSR_MIE = 772,
            // Token: 0x04000235 RID: 565
            CSR_MTVEC,
            // Token: 0x04000236 RID: 566
            CSR_MTVT = 775,
            // Token: 0x04000237 RID: 567
            CSR_MSCRATCH = 832,
            // Token: 0x04000238 RID: 568
            CSR_MEPC,
            // Token: 0x04000239 RID: 569
            CSR_MCAUSE,
            // Token: 0x0400023A RID: 570
            CSR_MTVAL,
            // Token: 0x0400023B RID: 571
            CSR_MIP,
            // Token: 0x0400023C RID: 572
            CSR_MNXTI,
            // Token: 0x0400023D RID: 573
            CSR_MILM_CTL = 1984,
            // Token: 0x0400023E RID: 574
            CSR_MDLM_CTL,
            // Token: 0x0400023F RID: 575
            CSR_MNVEC = 1987,
            // Token: 0x04000240 RID: 576
            CSR_MDCAUSE = 1993,
            // Token: 0x04000241 RID: 577
            CSR_MCACHE_CTL,
            // Token: 0x04000242 RID: 578
            CSR_MTVT2 = 2028,
            // Token: 0x04000243 RID: 579
            CSR_WFE = 2064,
            // Token: 0x04000244 RID: 580
            CSR_SLEEPVALUE,
            // Token: 0x04000245 RID: 581
            CSR_TXEVT,
            // Token: 0x04000246 RID: 582
            CSR_MCYCLELO = 2816,
            // Token: 0x04000247 RID: 583
            CSR_MINSTRETLO = 2818,
            // Token: 0x04000248 RID: 584
            CSR_MCYCLEHI = 2944,
            // Token: 0x04000249 RID: 585
            CSR_MINSTRETHI = 2946,
            // Token: 0x0400024A RID: 586
            CSR_MICFG_INFO = 4032,
            // Token: 0x0400024B RID: 587
            CSR_MDCFG_INFO,
            // Token: 0x0400024C RID: 588
            csr_mcfg_info
        }

        // Token: 0x02000027 RID: 39
        public enum GPRs : uint
        {
            // Token: 0x0400024E RID: 590
            GPR_ZERO = 4096U,
            // Token: 0x0400024F RID: 591
            GPR_RA,
            // Token: 0x04000250 RID: 592
            GPR_SP,
            // Token: 0x04000251 RID: 593
            GPR_GP,
            // Token: 0x04000252 RID: 594
            GPR_TP,
            // Token: 0x04000253 RID: 595
            GPR_T0,
            // Token: 0x04000254 RID: 596
            GPR_T1,
            // Token: 0x04000255 RID: 597
            GPR_T2,
            // Token: 0x04000256 RID: 598
            GPR_S0,
            // Token: 0x04000257 RID: 599
            GPR_S1,
            // Token: 0x04000258 RID: 600
            GPR_A0,
            // Token: 0x04000259 RID: 601
            GPR_A1,
            // Token: 0x0400025A RID: 602
            GPR_A2,
            // Token: 0x0400025B RID: 603
            GPR_A3,
            // Token: 0x0400025C RID: 604
            GPR_A4,
            // Token: 0x0400025D RID: 605
            GPR_A5,
            // Token: 0x0400025E RID: 606
            GPR_A6,
            // Token: 0x0400025F RID: 607
            GPR_A7,
            // Token: 0x04000260 RID: 608
            GPR_S2,
            // Token: 0x04000261 RID: 609
            GPR_S3,
            // Token: 0x04000262 RID: 610
            GPR_S4,
            // Token: 0x04000263 RID: 611
            GPR_S5,
            // Token: 0x04000264 RID: 612
            GPR_S6,
            // Token: 0x04000265 RID: 613
            GPR_S7,
            // Token: 0x04000266 RID: 614
            GPR_S8,
            // Token: 0x04000267 RID: 615
            GPR_S9,
            // Token: 0x04000268 RID: 616
            GPR_S10,
            // Token: 0x04000269 RID: 617
            GPR_S11,
            // Token: 0x0400026A RID: 618
            GPR_T3,
            // Token: 0x0400026B RID: 619
            GPR_T4,
            // Token: 0x0400026C RID: 620
            GPR_T5,
            // Token: 0x0400026D RID: 621
            GPR_T6
        }

        // Token: 0x02000028 RID: 40
        public struct dm_struct
        {
            // Token: 0x0400026E RID: 622
            public int abits;

            // Token: 0x0400026F RID: 623
            public int datacount;

            // Token: 0x04000270 RID: 624
            public int progbufsize;

            // Token: 0x04000271 RID: 625
            public uint sbcs;

            // Token: 0x04000272 RID: 626
            public ulong progbuf_address;

            // Token: 0x04000273 RID: 627
            public int dtmcs_idle;

            // Token: 0x04000274 RID: 628
            public int dmi_busy_delay;

            // Token: 0x04000275 RID: 629
            public bool abstract_read_csr_supported;

            // Token: 0x04000276 RID: 630
            public bool abstract_write_csr_supported;

            // Token: 0x04000277 RID: 631
            public bool abstract_read_fpr_supported;

            // Token: 0x04000278 RID: 632
            public bool abstract__write_fpr_support;

            // Token: 0x04000279 RID: 633
            public byte datasize;

            // Token: 0x0400027A RID: 634
            public byte dataaccess;

            // Token: 0x0400027B RID: 635
            public ushort dataaddr;

            // Token: 0x0400027C RID: 636
            public bool was_reset;

            // Token: 0x0400027D RID: 637
            public bool support_increment;

            // Token: 0x0400027E RID: 638
            public uint[] progbuf_cache;
        }

        // Token: 0x02000029 RID: 41
        public class riscv_program
        {
            // Token: 0x0400027F RID: 639
            public uint[] debug_buff = new uint[32];

            // Token: 0x04000280 RID: 640
            public int instruction_count;

            // Token: 0x04000281 RID: 641
            public bool[] writes_xreg = new bool[32];
        }

        // Token: 0x0200002A RID: 42
        public enum FlashRegs : uint
        {
            // Token: 0x04000283 RID: 643
            CLKDIV,
            // Token: 0x04000284 RID: 644
            CLKMODE = 4U,
            // Token: 0x04000285 RID: 645
            CLKSAMPLE = 8U,
            // Token: 0x04000286 RID: 646
            FORCE = 12U,
            // Token: 0x04000287 RID: 647
            CSID = 16U,
            // Token: 0x04000288 RID: 648
            CSDEF = 20U,
            // Token: 0x04000289 RID: 649
            CSMODE = 24U,
            // Token: 0x0400028A RID: 650
            VERSION = 28U,
            // Token: 0x0400028B RID: 651
            FMT = 64U,
            // Token: 0x0400028C RID: 652
            TXDATA = 72U,
            // Token: 0x0400028D RID: 653
            RXDATA = 76U,
            // Token: 0x0400028E RID: 654
            TXMARK = 80U,
            // Token: 0x0400028F RID: 655
            RXMARK = 84U,
            // Token: 0x04000290 RID: 656
            FCTRL = 96U,
            // Token: 0x04000291 RID: 657
            FFMT = 100U,
            // Token: 0x04000292 RID: 658
            IP = 116U,
            // Token: 0x04000293 RID: 659
            STATUS = 124U
        }

        // Token: 0x0200002B RID: 43
        public enum FlashCmdType
        {
            // Token: 0x04000295 RID: 661
            WR_EN,
            // Token: 0x04000296 RID: 662
            WR_DIS,
            // Token: 0x04000297 RID: 663
            WR_SR_EN,
            // Token: 0x04000298 RID: 664
            RD_SR_1,
            // Token: 0x04000299 RID: 665
            RD_SR_2,
            // Token: 0x0400029A RID: 666
            RD_SR_3,
            // Token: 0x0400029B RID: 667
            WR_SR_1,
            // Token: 0x0400029C RID: 668
            WR_SR_2,
            // Token: 0x0400029D RID: 669
            WR_SR_3,
            // Token: 0x0400029E RID: 670
            WR_SR_12,
            // Token: 0x0400029F RID: 671
            RD_DATA,
            // Token: 0x040002A0 RID: 672
            FAST_RD,
            // Token: 0x040002A1 RID: 673
            DUAL_OUT_FAST_RD,
            // Token: 0x040002A2 RID: 674
            DUAL_IO_FAST_RD,
            // Token: 0x040002A3 RID: 675
            QUAD_OUT_FAST_RD,
            // Token: 0x040002A4 RID: 676
            QUAD_IO_FAST_RD,
            // Token: 0x040002A5 RID: 677
            QUAD_IO_WORD_FAST_RD,
            // Token: 0x040002A6 RID: 678
            PAGE_PROGRAM,
            // Token: 0x040002A7 RID: 679
            QUAD_PAGE_PROGRAM,
            // Token: 0x040002A8 RID: 680
            FAST_PAGE_PROGRAM,
            // Token: 0x040002A9 RID: 681
            SECTOR_ERASE,
            // Token: 0x040002AA RID: 682
            BLOCK_ERASE_32K,
            // Token: 0x040002AB RID: 683
            BLOCK_ERASE_64K,
            // Token: 0x040002AC RID: 684
            CHIP_ERASE,
            // Token: 0x040002AD RID: 685
            RESET_EN,
            // Token: 0x040002AE RID: 686
            RESET,
            // Token: 0x040002AF RID: 687
            SET_BURST_WITH_WRAP,
            // Token: 0x040002B0 RID: 688
            PROGRAM_ERASE_SUSPEND,
            // Token: 0x040002B1 RID: 689
            PROGRAM_ERASE_RESUME,
            // Token: 0x040002B2 RID: 690
            RELEASE_PWR_DOWN,
            // Token: 0x040002B3 RID: 691
            ENTER_PWR_DOWN,
            // Token: 0x040002B4 RID: 692
            DEVICE_ID,
            // Token: 0x040002B5 RID: 693
            DEVICE_DUAL_ID,
            // Token: 0x040002B6 RID: 694
            DEVICE_QUAD_ID,
            // Token: 0x040002B7 RID: 695
            RD_ID,
            // Token: 0x040002B8 RID: 696
            RD_UNIQUE_ID,
            // Token: 0x040002B9 RID: 697
            HIGH_PERFORMANCE_MODE
        }
    }
}
