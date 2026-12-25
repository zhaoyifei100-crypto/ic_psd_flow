using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace G_Writer
{
    // Token: 0x02000006 RID: 6
    public partial class ImageUpgrade_Control : Form
    {
        // Token: 0x06000052 RID: 82 RVA: 0x000038BC File Offset: 0x00001ABC
        public static byte[] image_convert_byte(Image pic)
        {
            MemoryStream st = new MemoryStream();
            pic.Save(st, ImageFormat.Bmp);
            byte[] data = new byte[st.Length];
            st.Position = 0L;
            st.Read(data, 0, data.Length);
            st.Close();
            return data;
        }

        // Token: 0x06000053 RID: 83 RVA: 0x00003903 File Offset: 0x00001B03
        public static Image byte_convert_image(byte[] data)
        {
            return Image.FromStream(new MemoryStream(data));
        }

        // Token: 0x06000054 RID: 84 RVA: 0x00003910 File Offset: 0x00001B10
        public ImageUpgrade_Control()
        {
            this.InitializeComponent();
        }

        // Token: 0x06000055 RID: 85 RVA: 0x00003930 File Offset: 0x00001B30
        private void button2_Click(object sender, EventArgs e)
        {
            if (this.fullScreenHelper == null)
            {
                this.CreatImage();
                this.fullScreenHelper = new ImageUpgrade_Control.FullScreenHelper(this.ImageContent);
                this.fullScreenHelper.FullScreen(true, this.width, this.height, this.x, this.y);
                this.WriteContent();
                return;
            }
            this.fullScreenHelper.FullScreen(false, this.width, this.height, this.x, this.y);
            this.fullScreenHelper = null;
        }

        // Token: 0x06000056 RID: 86 RVA: 0x000039B4 File Offset: 0x00001BB4
        private void ImageContent_DoubleClick(object sender, EventArgs e)
        {
            if (this.fullScreenHelper == null)
            {
                this.fullScreenHelper = new ImageUpgrade_Control.FullScreenHelper(this.ImageContent);
                this.fullScreenHelper.FullScreen(true, this.width, this.height, this.x, this.y);
                return;
            }
            this.fullScreenHelper.FullScreen(false, this.width, this.height, this.x, this.y);
            this.fullScreenHelper = null;
        }

        // Token: 0x06000057 RID: 87 RVA: 0x00003A2C File Offset: 0x00001C2C
        private void bt_load_log_Click(object sender, EventArgs e)
        {
            OpenFileDialog op = new OpenFileDialog();
            op.Filter = "(*.BMP)|*.BMP";
            if (op.ShowDialog() == DialogResult.OK)
            {
                op.FileName.ToString();
                Bitmap logo = (Bitmap)Image.FromFile(op.FileName);
                int logo_width = logo.Width;
                int logo_height = logo.Height;
                Console.WriteLine("Load Bitmap " + logo_width.ToString() + ", " + logo_height.ToString());
                this.logo_raw = ImageUpgrade_Control.image_convert_byte(logo);
                ushort h = (ushort)logo_width;
                ushort v_ = (ushort)logo_height;
                uint bytes = (uint)(logo_width * logo_height * 3);
                uint attribute = 268435456U | bytes;
                this.logo_data = new byte[bytes + 8U];
                this.logo_data[0] = (byte)attribute;
                this.logo_data[1] = (byte)(attribute >> 8);
                this.logo_data[2] = (byte)(attribute >> 16);
                this.logo_data[3] = (byte)(attribute >> 24);
                this.logo_data[4] = (byte)h;
                this.logo_data[5] = (byte)(h >> 8);
                this.logo_data[6] = (byte)v_;
                this.logo_data[7] = (byte)(v_ >> 8);
                for (int lines = 0; lines < logo_height; lines++)
                {
                    for (int pixels = 0; pixels < logo_width; pixels++)
                    {
                        int raw_idx = (lines * logo_width + pixels) * 3;
                        int b = (int)this.logo_raw[54 + raw_idx];
                        int g = (int)this.logo_raw[54 + raw_idx + 1];
                        int r = (int)this.logo_raw[54 + raw_idx + 2];
                        int y = 66 * r + 129 * g + 25 * b + 128 >> 8;
                        if (y > 255)
                        {
                            y = 255;
                        }
                        else if (y < 0)
                        {
                            y = 0;
                        }
                        int cb = (-38 * r - 74 * g + 112 * b + 128 >> 8) + 128;
                        if (cb > 255)
                        {
                            cb = 255;
                        }
                        else if (cb < 0)
                        {
                            cb = 0;
                        }
                        int cr = (112 * r - 94 * g - 18 * b + 128 >> 8) + 128;
                        if (cr > 255)
                        {
                            cr = 255;
                        }
                        else if (cr < 0)
                        {
                            cr = 0;
                        }
                        int new_idx = ((logo_height - lines - 1) * logo_width + pixels) * 3;
                        this.logo_data[8 + new_idx] = (byte)cb;
                        this.logo_data[8 + new_idx + 1] = (byte)y;
                        this.logo_data[8 + new_idx + 2] = (byte)cr;
                    }
                }
                this.logo_size = bytes + 8U;
                this.logo_crc = this.xcrc32(this.logo_data, (int)(bytes + 8U));
            }
        }

        // Token: 0x06000058 RID: 88 RVA: 0x00003CAC File Offset: 0x00001EAC
        public void CreatImage()
        {
            Screen cur_screen = Screen.FromPoint(base.Location);
            Console.WriteLine("Current screen size " + cur_screen.Bounds.ToString());
            this.width = cur_screen.Bounds.Width;
            this.height = cur_screen.Bounds.Height;
            this.x = cur_screen.Bounds.X;
            this.y = cur_screen.Bounds.Y;
        }

        // Token: 0x06000059 RID: 89 RVA: 0x00003D38 File Offset: 0x00001F38
        public void write_content_data(ref byte[] pic, ref int pidx, ref int bidx, int len, byte[] buf)
        {
            bidx = pidx * 3;
            Console.WriteLine("Save Content PixelIdx = " + pidx.ToString() + ", bidx = " + bidx.ToString());
            for (int i = 0; i < len; i++)
            {
                byte[] array = pic;
                int num = bidx;
                bidx = num + 1;
                array[num] = (byte)(8 | ((int)(buf[i] & 15) << 4));
                byte[] array2 = pic;
                num = bidx;
                bidx = num + 1;
                array2[num] = 8 | (buf[i] & 240);
            }
            pidx = (bidx + 2) / 3;
            pidx = (pidx / 8 << 3) + 8;
            bidx = 3 * pidx;
            Console.WriteLine("New PixelIdx = " + pidx.ToString() + ", bidx = " + bidx.ToString());
        }

        // Token: 0x0600005A RID: 90 RVA: 0x00003DE4 File Offset: 0x00001FE4
        public void write_header_data(ref byte[] pic, ref int pidx, ref int bidx, ushort head_type, ushort len, byte[] buf)
        {
            ushort crc = 0;
            bidx = pidx * 3;
            Console.WriteLine("Start PixelIdx = " + pidx.ToString() + ", bidx = " + bidx.ToString());
            byte[] tmp = new byte[(int)(12 + len + 2 + 4)];
            tmp[0] = 195;
            tmp[1] = 195;
            tmp[2] = (byte)head_type;
            tmp[3] = (byte)(head_type >> 8);
            crc += head_type;
            tmp[4] = 195;
            tmp[5] = 195;
            tmp[6] = (byte)len;
            tmp[7] = (byte)(len >> 8);
            crc += len;
            for (int i = 0; i < (int)len; i++)
            {
                tmp[8 + i] = buf[i];
                crc += (ushort)buf[i];
            }
            if ((len & 1) == 1)
            {
                tmp[(int)(8 + len + 1)] = 0;
                len += 1;
            }
            tmp[(int)(8 + len)] = 60;
            tmp[(int)(8 + len + 1)] = 60;
            tmp[(int)(8 + len + 2)] = (byte)crc;
            tmp[(int)(8 + len + 3)] = (byte)(crc >> 8);
            tmp[(int)(8 + len + 4)] = 60;
            tmp[(int)(8 + len + 5)] = 60;
            for (int j = 0; j < (int)(12 + len + 2); j++)
            {
                byte[] array = pic;
                int num = bidx;
                bidx = num + 1;
                array[num] = (byte)(8 | ((int)(tmp[j] & 15) << 4));
                byte[] array2 = pic;
                num = bidx;
                bidx = num + 1;
                array2[num] = 8 | (tmp[j] & 240);
            }
            pidx = (bidx + 2) / 3;
            pidx = (pidx / 8 << 3) + 8;
            bidx = 3 * pidx;
            Console.WriteLine("New PixelIdx = " + pidx.ToString() + ", bidx = " + bidx.ToString());
        }

        // Token: 0x0600005B RID: 91 RVA: 0x00003F60 File Offset: 0x00002160
        public void WriteContent()
        {
            this.ImageContent.BackColor = Color.Black;
            this.ImageContent.Image = new Bitmap(this.width, this.height);
            Graphics.FromImage(this.ImageContent.Image).Clear(Color.Black);
            Console.WriteLine("Content " + this.ImageContent.Image.Size.ToString());
            byte[] pic_buf = new byte[this.width * this.height * 3];
            int pidx = 0;
            int bidx = 0;
            byte[] buf = new byte[]
            {
                71, 83, 86, 95, 57, 48, 48, 49, 95, 70,
                80, 71, 65, 95, 118, 49, 46, 48, 48
            };
            this.write_header_data(ref pic_buf, ref pidx, ref bidx, 0, (ushort)buf.Length, buf);
            uint position = 800U;
            byte[] tg_buf = new byte[]
            {
                4,
                0,
                (byte)this.logo_crc,
                (byte)(this.logo_crc >> 8),
                (byte)(this.logo_crc >> 16),
                (byte)(this.logo_crc >> 24),
                (byte)position,
                (byte)(position >> 8),
                (byte)(position >> 16),
                (byte)(position >> 24),
                (byte)this.logo_size,
                (byte)(this.logo_size >> 8),
                (byte)(this.logo_size >> 16),
                (byte)(this.logo_size >> 24)
            };
            this.write_header_data(ref pic_buf, ref pidx, ref bidx, 1, (ushort)tg_buf.Length, tg_buf);
            byte[] end_buf = new byte[] { byte.MaxValue, byte.MaxValue };
            this.write_header_data(ref pic_buf, ref pidx, ref bidx, 255, (ushort)end_buf.Length, end_buf);
            if (this.logo_data != null)
            {
                pidx = (int)position;
                this.write_content_data(ref pic_buf, ref pidx, ref bidx, this.logo_data.Length, this.logo_data);
            }
            byte[] array = new byte[]
            {
                1,
                0,
                (byte)this.code_a_crc,
                (byte)(this.code_a_crc >> 8),
                (byte)(this.code_a_crc >> 16),
                (byte)(this.code_a_crc >> 24),
                (byte)position,
                (byte)(position >> 8),
                (byte)(position >> 16),
                (byte)(position >> 24),
                (byte)this.code_a_size,
                (byte)(this.code_a_size >> 8),
                (byte)(this.code_a_size >> 16),
                (byte)(this.code_a_size >> 24)
            };
            byte[] array2 = new byte[]
            {
                1,
                0,
                (byte)this.code_b_crc,
                (byte)(this.code_b_crc >> 8),
                (byte)(this.code_b_crc >> 16),
                (byte)(this.code_b_crc >> 24),
                (byte)position,
                (byte)(position >> 8),
                (byte)(position >> 16),
                (byte)(position >> 24),
                (byte)this.code_b_size,
                (byte)(this.code_b_size >> 8),
                (byte)(this.code_b_size >> 16),
                (byte)(this.code_b_size >> 24)
            };
            Bitmap bmp = new Bitmap(this.width, this.height, PixelFormat.Format24bppRgb);
            BitmapData bmpdata = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.WriteOnly, bmp.PixelFormat);
            Marshal.Copy(pic_buf, 0, bmpdata.Scan0, pic_buf.Length);
            bmp.UnlockBits(bmpdata);
            this.ImageContent.Image = bmp;
        }

        // Token: 0x0600005C RID: 92 RVA: 0x000042A8 File Offset: 0x000024A8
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

        // Token: 0x04000045 RID: 69
        private Image image_pic;

        // Token: 0x04000046 RID: 70
        private byte[] logo_data;

        // Token: 0x04000047 RID: 71
        private byte[] logo_raw;

        // Token: 0x04000048 RID: 72
        private uint logo_crc;

        // Token: 0x04000049 RID: 73
        private uint code_a_crc;

        // Token: 0x0400004A RID: 74
        private uint code_b_crc;

        // Token: 0x0400004B RID: 75
        private uint logo_size;

        // Token: 0x0400004C RID: 76
        private uint code_a_size;

        // Token: 0x0400004D RID: 77
        private uint code_b_size;

        // Token: 0x0400004E RID: 78
        private bool fullscreen;

        // Token: 0x0400004F RID: 79
        private ImageUpgrade_Control.FullScreenHelper fullScreenHelper;

        // Token: 0x04000050 RID: 80
        private int width = 100;

        // Token: 0x04000051 RID: 81
        private int height = 100;

        // Token: 0x04000052 RID: 82
        private int x;

        // Token: 0x04000053 RID: 83
        private int y;

        // Token: 0x02000012 RID: 18
        public struct WINDOWPLACEMENT
        {
            // Token: 0x040001B9 RID: 441
            public uint length;

            // Token: 0x040001BA RID: 442
            public uint flags;

            // Token: 0x040001BB RID: 443
            public uint showCmd;

            // Token: 0x040001BC RID: 444
            public ImageUpgrade_Control.POINT ptMinPosition;

            // Token: 0x040001BD RID: 445
            public ImageUpgrade_Control.POINT ptMaxPosition;

            // Token: 0x040001BE RID: 446
            public ImageUpgrade_Control.RECT rcNormalPosition;
        }

        // Token: 0x02000013 RID: 19
        public struct POINT
        {
            // Token: 0x040001BF RID: 447
            public int x;

            // Token: 0x040001C0 RID: 448
            public int y;
        }

        // Token: 0x02000014 RID: 20
        public struct RECT
        {
            // Token: 0x040001C1 RID: 449
            public int left;

            // Token: 0x040001C2 RID: 450
            public int top;

            // Token: 0x040001C3 RID: 451
            public int right;

            // Token: 0x040001C4 RID: 452
            public int bottom;
        }

        // Token: 0x02000015 RID: 21
        public class ShellSDK
        {
            // Token: 0x06000172 RID: 370
            [DllImport("User32.dll")]
            public static extern bool LockWindowUpdate(IntPtr hWndLock);

            // Token: 0x06000173 RID: 371
            [DllImport("User32.dll")]
            public static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

            // Token: 0x06000174 RID: 372
            [DllImport("User32.dll")]
            public static extern bool SetWindowPlacement(IntPtr hWnd, ref ImageUpgrade_Control.WINDOWPLACEMENT lpwndpl);

            // Token: 0x06000175 RID: 373
            [DllImport("User32.dll")]
            public static extern bool SetForegroundWindow(IntPtr hWnd);

            // Token: 0x06000176 RID: 374
            [DllImport("User32.dll")]
            public static extern IntPtr GetDesktopWindow();

            // Token: 0x06000177 RID: 375
            [DllImport("User32.dll")]
            public static extern bool GetWindowPlacement(IntPtr hWnd, ref ImageUpgrade_Control.WINDOWPLACEMENT lpwndpl);

            // Token: 0x06000178 RID: 376
            [DllImport("User32.dll")]
            public static extern int GetSystemMetrics(int nIndex);

            // Token: 0x06000179 RID: 377
            [DllImport("user32.dll", SetLastError = true)]
            public static extern IntPtr GetParent(IntPtr hWnd);

            // Token: 0x0600017A RID: 378
            [DllImport("user32.dll", CharSet = CharSet.Auto)]
            public static extern int SetWindowPos(IntPtr hWnd, int hWndInsertAfter, int x, int y, int Width, int Height, int flags);

            // Token: 0x0600017B RID: 379
            [DllImport("user32.dll", CharSet = CharSet.Auto)]
            public static extern IntPtr GetForegroundWindow();

            // Token: 0x0600017C RID: 380
            [DllImport("user32")]
            public static extern bool GetWindowRect(IntPtr hwnd, out ImageUpgrade_Control.RECT lpRect);

            // Token: 0x0600017D RID: 381
            [DllImport("user32.dll")]
            public static extern uint ScreenToClient(IntPtr hwnd, ref ImageUpgrade_Control.POINT p);
        }

        // Token: 0x02000016 RID: 22
        public abstract class FullScreenObject
        {
            // Token: 0x0600017F RID: 383
            public abstract void FullScreen(bool flag, int nScreenWidth, int nScreenHeight, int x, int y);
        }

        // Token: 0x02000017 RID: 23
        public class FullScreenHelper : ImageUpgrade_Control.FullScreenObject
        {
            // Token: 0x06000181 RID: 385 RVA: 0x00012F80 File Offset: 0x00011180
            public FullScreenHelper(Control control)
            {
                this.m_control = control;
            }

            // Token: 0x06000182 RID: 386 RVA: 0x00012F9C File Offset: 0x0001119C
            public override void FullScreen(bool flag, int nScreenWidth, int nScreenHeight, int x, int y)
            {
                this.m_bFullScreen = flag;
                if (!this.m_bFullScreen)
                {
                    this.m_control.Dock = this.old_docker_style;
                    this.m_control.Left = this.old_left;
                    this.m_control.Top = this.old_top;
                    this.m_control.Width = this.old_width;
                    this.m_control.Height = this.old_height;
                    ImageUpgrade_Control.ShellSDK.SetParent(this.m_control.Handle, this.m_OldWndParent);
                }
                else
                {
                    this.old_docker_style = this.m_control.Dock;
                    this.old_left = this.m_control.Left;
                    this.old_width = this.m_control.Width;
                    this.old_height = this.m_control.Height;
                    this.old_top = this.m_control.Top;
                    this.m_OldWndParent = ImageUpgrade_Control.ShellSDK.GetParent(this.m_control.Handle);
                    this.m_control.Dock = DockStyle.None;
                    this.m_control.Left = 0;
                    this.m_control.Top = 0;
                    this.m_control.Width = nScreenWidth;
                    this.m_control.Height = nScreenHeight;
                    Console.WriteLine(nScreenWidth.ToString());
                    Console.WriteLine(nScreenHeight.ToString());
                    ImageUpgrade_Control.ShellSDK.SetParent(this.m_control.Handle, ImageUpgrade_Control.ShellSDK.GetDesktopWindow());
                    ImageUpgrade_Control.ShellSDK.SetWindowPos(this.m_control.Handle, -1, x, y, nScreenWidth, nScreenHeight, 0);
                }
                this.m_bFullScreen = !this.m_bFullScreen;
            }

            // Token: 0x040001C5 RID: 453
            public bool m_bFullScreen;

            // Token: 0x040001C6 RID: 454
            private ImageUpgrade_Control.WINDOWPLACEMENT m_OldWndPlacement;

            // Token: 0x040001C7 RID: 455
            private Control m_control;

            // Token: 0x040001C8 RID: 456
            private IntPtr m_OldWndParent = IntPtr.Zero;

            // Token: 0x040001C9 RID: 457
            private DockStyle old_docker_style;

            // Token: 0x040001CA RID: 458
            private int old_left;

            // Token: 0x040001CB RID: 459
            private int old_width;

            // Token: 0x040001CC RID: 460
            private int old_height;

            // Token: 0x040001CD RID: 461
            private int old_top;
        }
    }
}
