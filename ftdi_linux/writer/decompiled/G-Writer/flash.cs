using System;

namespace G_Writer
{
    // Token: 0x02000003 RID: 3
    public class flash
    {
        // Token: 0x04000008 RID: 8
        public string flash_name;

        // Token: 0x04000009 RID: 9
        public uint flash_id;

        // Token: 0x0400000A RID: 10
        public uint flash_sr_bytes;

        // Token: 0x0400000B RID: 11
        public uint flash_page_size;

        // Token: 0x0400000C RID: 12
        public uint flash_size;

        // Token: 0x0400000D RID: 13
        public uint flash_boot_offset;

        // Token: 0x0400000E RID: 14
        public uint flash_boot_length;

        // Token: 0x0400000F RID: 15
        public uint flash_partition_1_offset;

        // Token: 0x04000010 RID: 16
        public uint flash_partition_1_length;

        // Token: 0x04000011 RID: 17
        public uint flash_partition_2_offset;

        // Token: 0x04000012 RID: 18
        public uint flash_partition_2_length;

        // Token: 0x04000013 RID: 19
        public byte cmd_rd_sr;

        // Token: 0x04000014 RID: 20
        public byte cmd_wr_en;

        // Token: 0x04000015 RID: 21
        public byte cmd_wr_dis;

        // Token: 0x04000016 RID: 22
        public byte cmd_wr_sr_en;

        // Token: 0x04000017 RID: 23
        public byte cmd_wr_sr;

        // Token: 0x04000018 RID: 24
        public byte cmd_chip_erase;

        // Token: 0x04000019 RID: 25
        public byte cmd_sector_erase;

        // Token: 0x0400001A RID: 26
        public byte cmd_page_program;
    }
}
