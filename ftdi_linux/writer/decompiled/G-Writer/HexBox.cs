using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace G_Writer
{
    // Token: 0x02000004 RID: 4
    [Designer(typeof(HexBoxDesigner))]
    public class HexBox : Control
    {
        // Token: 0x17000001 RID: 1
        // (get) Token: 0x0600000C RID: 12 RVA: 0x000027A9 File Offset: 0x000009A9
        // (set) Token: 0x0600000D RID: 13 RVA: 0x000027B4 File Offset: 0x000009B4
        [Description("需要显示的数据")]
        [Category("Customs")]
        public byte[] ByteData
        {
            get
            {
                return this._ByteData;
            }
            set
            {
                if (value == this._ByteData)
                {
                    return;
                }
                if (value != null)
                {
                    this.m_nLineCount = (int)Math.Ceiling((double)value.Length / 16.0);
                }
                this._ByteData = value;
                this._SelectedDataIndex = 0;
                this._SelectionStartIndex = 0;
                this._SelectionEndIndex = 0;
                base.Invalidate();
            }
        }

        // Token: 0x17000002 RID: 2
        // (get) Token: 0x0600000E RID: 14 RVA: 0x0000280A File Offset: 0x00000A0A
        // (set) Token: 0x0600000F RID: 15 RVA: 0x00002812 File Offset: 0x00000A12
        [Description("滚动条滑块高亮颜色")]
        [DefaultValue(typeof(Color), "LightGray")]
        [Category("Customs")]
        public Color ScrollHighColor
        {
            get
            {
                return this._ScrollHighColor;
            }
            set
            {
                this._ScrollHighColor = value;
            }
        }

        // Token: 0x17000003 RID: 3
        // (get) Token: 0x06000010 RID: 16 RVA: 0x0000281B File Offset: 0x00000A1B
        // (set) Token: 0x06000011 RID: 17 RVA: 0x00002823 File Offset: 0x00000A23
        [Description("滚动条滑块默认颜色")]
        [DefaultValue(typeof(Color), "Gray")]
        [Category("Customs")]
        public Color ScrollForeColor
        {
            get
            {
                return this._ScrollForeColor;
            }
            set
            {
                this._ScrollForeColor = value;
            }
        }

        // Token: 0x17000004 RID: 4
        // (get) Token: 0x06000012 RID: 18 RVA: 0x0000282C File Offset: 0x00000A2C
        // (set) Token: 0x06000013 RID: 19 RVA: 0x00002834 File Offset: 0x00000A34
        [Description("滚动条背景颜色")]
        [DefaultValue(typeof(Color), "Wheat")]
        [Category("Customs")]
        public Color ScrollBackColor
        {
            get
            {
                return this._ScrollBackColor;
            }
            set
            {
                this._ScrollBackColor = value;
            }
        }

        // Token: 0x17000005 RID: 5
        // (get) Token: 0x06000014 RID: 20 RVA: 0x0000283D File Offset: 0x00000A3D
        // (set) Token: 0x06000015 RID: 21 RVA: 0x00002845 File Offset: 0x00000A45
        [Description("地址列颜色")]
        [DefaultValue(typeof(Color), "Blue")]
        [Category("Customs")]
        public Color AddrColor
        {
            get
            {
                return this._AddrColor;
            }
            set
            {
                this._AddrColor = value;
            }
        }

        // Token: 0x17000006 RID: 6
        // (get) Token: 0x06000016 RID: 22 RVA: 0x0000284E File Offset: 0x00000A4E
        // (set) Token: 0x06000017 RID: 23 RVA: 0x00002856 File Offset: 0x00000A56
        [Description("行头颜色")]
        [DefaultValue(typeof(Color), "Green")]
        [Category("Customs")]
        public Color HeadColor
        {
            get
            {
                return this._HeadColor;
            }
            set
            {
                this._HeadColor = value;
            }
        }

        // Token: 0x17000007 RID: 7
        // (get) Token: 0x06000018 RID: 24 RVA: 0x0000285F File Offset: 0x00000A5F
        // (set) Token: 0x06000019 RID: 25 RVA: 0x00002867 File Offset: 0x00000A67
        [Description("线条颜色")]
        [DefaultValue(typeof(Color), "Orange")]
        [Category("Customs")]
        public Color HeadLineColor
        {
            get
            {
                return this._HeadLineColor;
            }
            set
            {
                this._HeadLineColor = value;
            }
        }

        // Token: 0x17000008 RID: 8
        // (get) Token: 0x0600001A RID: 26 RVA: 0x00002870 File Offset: 0x00000A70
        // (set) Token: 0x0600001B RID: 27 RVA: 0x00002878 File Offset: 0x00000A78
        [Description("16进制前景颜色")]
        [DefaultValue(typeof(Color), "Black")]
        [Category("Customs")]
        public Color HexForeColor
        {
            get
            {
                return this._HexForeColor;
            }
            set
            {
                this._HexForeColor = value;
            }
        }

        // Token: 0x17000009 RID: 9
        // (get) Token: 0x0600001C RID: 28 RVA: 0x00002881 File Offset: 0x00000A81
        // (set) Token: 0x0600001D RID: 29 RVA: 0x00002889 File Offset: 0x00000A89
        [Description("16进制高亮数据前景颜色")]
        [DefaultValue(typeof(Color), "White")]
        [Category("Customs")]
        public Color HexHighForeColor
        {
            get
            {
                return this._HexHighForeColor;
            }
            set
            {
                this._HexHighForeColor = value;
            }
        }

        // Token: 0x1700000A RID: 10
        // (get) Token: 0x0600001E RID: 30 RVA: 0x00002892 File Offset: 0x00000A92
        // (set) Token: 0x0600001F RID: 31 RVA: 0x0000289A File Offset: 0x00000A9A
        [Description("16进制高亮数据背景颜色")]
        [DefaultValue(typeof(Color), "Blue")]
        [Category("Customs")]
        public Color HexHighBackColor
        {
            get
            {
                return this._HexHighBackColor;
            }
            set
            {
                this._HexHighBackColor = value;
            }
        }

        // Token: 0x1700000B RID: 11
        // (get) Token: 0x06000020 RID: 32 RVA: 0x000028A3 File Offset: 0x00000AA3
        // (set) Token: 0x06000021 RID: 33 RVA: 0x000028AB File Offset: 0x00000AAB
        [Description("16进制选中数据前景颜色")]
        [DefaultValue(typeof(Color), "DarkCyan")]
        [Category("Customs")]
        public Color HexSelectedForeColor
        {
            get
            {
                return this._HexSelectedForeColor;
            }
            set
            {
                this._HexSelectedForeColor = value;
            }
        }

        // Token: 0x1700000C RID: 12
        // (get) Token: 0x06000022 RID: 34 RVA: 0x000028B4 File Offset: 0x00000AB4
        // (set) Token: 0x06000023 RID: 35 RVA: 0x000028BC File Offset: 0x00000ABC
        [Description("16进制选中数据背景颜色")]
        [DefaultValue(typeof(Color), "LightGray")]
        [Category("Customs")]
        public Color HexSelectedBackColor
        {
            get
            {
                return this._HexSelectedBackColor;
            }
            set
            {
                this._HexSelectedBackColor = value;
            }
        }

        // Token: 0x1700000D RID: 13
        // (get) Token: 0x06000024 RID: 36 RVA: 0x000028C5 File Offset: 0x00000AC5
        // (set) Token: 0x06000025 RID: 37 RVA: 0x000028CD File Offset: 0x00000ACD
        [Description("ASCII前景颜色")]
        [DefaultValue(typeof(Color), "Black")]
        [Category("Customs")]
        public Color ASCIIForeColor
        {
            get
            {
                return this._ASCIIForeColor;
            }
            set
            {
                this._ASCIIForeColor = value;
            }
        }

        // Token: 0x1700000E RID: 14
        // (get) Token: 0x06000026 RID: 38 RVA: 0x000028D6 File Offset: 0x00000AD6
        // (set) Token: 0x06000027 RID: 39 RVA: 0x000028DE File Offset: 0x00000ADE
        [Description("ASCII高亮数据前景颜色")]
        [DefaultValue(typeof(Color), "White")]
        [Category("Customs")]
        public Color ASCIIHighForeColor
        {
            get
            {
                return this._ASCIIHighForeColor;
            }
            set
            {
                this._ASCIIHighForeColor = value;
            }
        }

        // Token: 0x1700000F RID: 15
        // (get) Token: 0x06000028 RID: 40 RVA: 0x000028E7 File Offset: 0x00000AE7
        // (set) Token: 0x06000029 RID: 41 RVA: 0x000028EF File Offset: 0x00000AEF
        [Description("ASCII高亮数据背景颜色")]
        [DefaultValue(typeof(Color), "Blue")]
        [Category("Customs")]
        public Color ASCIIHighBackColor
        {
            get
            {
                return this._ASCIIHighBackColor;
            }
            set
            {
                this._ASCIIHighBackColor = value;
            }
        }

        // Token: 0x17000010 RID: 16
        // (get) Token: 0x0600002A RID: 42 RVA: 0x000028F8 File Offset: 0x00000AF8
        // (set) Token: 0x0600002B RID: 43 RVA: 0x00002900 File Offset: 0x00000B00
        [Description("ASCII选中数据前景颜色")]
        [DefaultValue(typeof(Color), "DarkCyan")]
        [Category("Customs")]
        public Color ASCIISelectedForeColor
        {
            get
            {
                return this._ASCIISelectedForeColor;
            }
            set
            {
                this._ASCIISelectedForeColor = value;
            }
        }

        // Token: 0x17000011 RID: 17
        // (get) Token: 0x0600002C RID: 44 RVA: 0x00002909 File Offset: 0x00000B09
        // (set) Token: 0x0600002D RID: 45 RVA: 0x00002911 File Offset: 0x00000B11
        [Description("ASCII选中数据背景颜色")]
        [DefaultValue(typeof(Color), "LightGray")]
        [Category("Customs")]
        public Color ASCIISelectedBackColor
        {
            get
            {
                return this._ASCIISelectedBackColor;
            }
            set
            {
                this._ASCIISelectedBackColor = value;
            }
        }

        // Token: 0x17000012 RID: 18
        // (get) Token: 0x0600002E RID: 46 RVA: 0x0000291A File Offset: 0x00000B1A
        // (set) Token: 0x0600002F RID: 47 RVA: 0x00002922 File Offset: 0x00000B22
        [Description("选中数据开始索引")]
        [Browsable(false)]
        [DefaultValue(0)]
        [Category("Customs")]
        public int SelectionStartIndex
        {
            get
            {
                return this._SelectionStartIndex;
            }
            set
            {
                if (this._SelectionStartIndex == value)
                {
                    return;
                }
                this._SelectionStartIndex = value;
                base.Invalidate();
            }
        }

        // Token: 0x17000013 RID: 19
        // (get) Token: 0x06000030 RID: 48 RVA: 0x0000293B File Offset: 0x00000B3B
        // (set) Token: 0x06000031 RID: 49 RVA: 0x00002943 File Offset: 0x00000B43
        [Description("选中数据结束索引")]
        [Browsable(false)]
        [DefaultValue(0)]
        [Category("Customs")]
        public int SelectionEndIndex
        {
            get
            {
                return this._SelectionEndIndex;
            }
            set
            {
                if (this._SelectionEndIndex == value)
                {
                    return;
                }
                this._SelectionEndIndex = value;
                base.Invalidate();
            }
        }

        // Token: 0x17000014 RID: 20
        // (get) Token: 0x06000032 RID: 50 RVA: 0x0000295C File Offset: 0x00000B5C
        // (set) Token: 0x06000033 RID: 51 RVA: 0x00002964 File Offset: 0x00000B64
        [Description("选中高亮数据索引")]
        [Browsable(false)]
        [DefaultValue(0)]
        [Category("Customs")]
        public int SelectedDataIndex
        {
            get
            {
                return this._SelectedDataIndex;
            }
            set
            {
                if (value < 0)
                {
                    return;
                }
                if (this._ByteData == null)
                {
                    return;
                }
                if (value >= this._ByteData.Length)
                {
                    value = this._ByteData.Length - 1;
                }
                if (this._SelectedDataIndex == value)
                {
                    return;
                }
                this._SelectedDataIndex = value;
                base.Invalidate();
            }
        }

        // Token: 0x17000015 RID: 21
        // (get) Token: 0x06000034 RID: 52 RVA: 0x000029A2 File Offset: 0x00000BA2
        // (set) Token: 0x06000035 RID: 53 RVA: 0x000029AA File Offset: 0x00000BAA
        [Description("起始地址")]
        [DefaultValue(0)]
        [Category("Customs")]
        public int StartAddr
        {
            get
            {
                return this._StartAddr;
            }
            set
            {
                if (value < 0)
                {
                    return;
                }
                this._StartAddr = value - value % 16;
                base.Invalidate();
            }
        }

        // Token: 0x17000016 RID: 22
        // (get) Token: 0x06000036 RID: 54 RVA: 0x000029C3 File Offset: 0x00000BC3
        // (set) Token: 0x06000037 RID: 55 RVA: 0x000029CB File Offset: 0x00000BCB
        [Description("滚动条的宽度")]
        [DefaultValue(5)]
        [Category("Customs")]
        public int ScrollWidth
        {
            get
            {
                return this._ScrollWidth;
            }
            set
            {
                this._ScrollWidth = value;
            }
        }

        // Token: 0x17000017 RID: 23
        // (get) Token: 0x06000038 RID: 56 RVA: 0x000029D4 File Offset: 0x00000BD4
        // (set) Token: 0x06000039 RID: 57 RVA: 0x000029DC File Offset: 0x00000BDC
        [Description("起始绘制行索引")]
        [Browsable(false)]
        [Category("Customs")]
        public int TopLineStartIndex
        {
            get
            {
                return this._TopLineStartIndex;
            }
            set
            {
                this._TopLineStartIndex = value;
                if (this._TopLineStartIndex > this.m_nLineCount - this.m_nLinesForDraw + 1)
                {
                    this._TopLineStartIndex = this.m_nLineCount - this.m_nLinesForDraw + 1;
                }
                if (this._TopLineStartIndex < 0)
                {
                    this._TopLineStartIndex = 0;
                }
                base.Invalidate();
            }
        }

        // Token: 0x17000018 RID: 24
        // (get) Token: 0x0600003A RID: 58 RVA: 0x00002A32 File Offset: 0x00000C32
        // (set) Token: 0x0600003B RID: 59 RVA: 0x00002A3C File Offset: 0x00000C3C
        [Description("画布水平位置偏移量")]
        [Browsable(false)]
        [DefaultValue(0)]
        [Category("Customs")]
        public int LeftOffset
        {
            get
            {
                return this._LeftOffset;
            }
            set
            {
                this._LeftOffset = value;
                if (this._LeftOffset < this.m_rectHScroll.Width - this.m_nCanvsWidth)
                {
                    this._LeftOffset = this.m_rectHScroll.Width - this.m_nCanvsWidth;
                }
                if (this._LeftOffset > 0)
                {
                    this._LeftOffset = 0;
                }
                base.Invalidate();
            }
        }

        // Token: 0x0600003C RID: 60 RVA: 0x00002A98 File Offset: 0x00000C98
        public HexBox()
        {
            base.SetStyle(ControlStyles.UserPaint, true);
            base.SetStyle(ControlStyles.ResizeRedraw, true);
            base.SetStyle(ControlStyles.AllPaintingInWmPaint, true);
            base.SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            base.SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            this.Font = new Font("Courier New", 10f);
            this.BackColor = Color.White;
            base.Width = this.m_nCanvsWidth + this._ScrollWidth;
            base.Height = (int)((double)base.Width * 0.618);
        }

        // Token: 0x17000019 RID: 25
        // (get) Token: 0x0600003D RID: 61 RVA: 0x00002BE2 File Offset: 0x00000DE2
        // (set) Token: 0x0600003E RID: 62 RVA: 0x00002BEC File Offset: 0x00000DEC
        public override Font Font
        {
            get
            {
                return base.Font;
            }
            set
            {
                if (TextRenderer.MeasureText("i", value).Width != TextRenderer.MeasureText("W", value).Width)
                {
                    throw new ArgumentException("字体必须为等宽字体");
                }
                base.Font = value;
                this.Init();
            }
        }

        // Token: 0x0600003F RID: 63 RVA: 0x00002C3C File Offset: 0x00000E3C
        protected override void OnResize(EventArgs e)
        {
            int temp = this.m_nLinesForDraw;
            this.m_nLinesForDraw = (int)Math.Ceiling((double)base.Height / (double)this.Font.Height) - 1;
            if (this.m_nLinesForDraw - temp > 0)
            {
                this._TopLineStartIndex -= this.m_nLinesForDraw - temp;
            }
            if (this._TopLineStartIndex < 0)
            {
                this._TopLineStartIndex = 0;
            }
            if (base.Width - this._ScrollWidth - this._LeftOffset >= this.m_nCanvsWidth)
            {
                this._LeftOffset = base.Width - this._ScrollWidth - this.m_nCanvsWidth;
                if (this._LeftOffset > 0)
                {
                    this._LeftOffset = 0;
                }
            }
            base.OnResize(e);
        }

        // Token: 0x06000040 RID: 64 RVA: 0x00002CF0 File Offset: 0x00000EF0
        protected override void OnMouseMove(MouseEventArgs e)
        {
            this.m_ptCurrent = e.Location;
            if (this.m_rectVScrollTrack.Contains(this.m_ptCurrent) || this.m_bMoveVScroll)
            {
                if (!this.m_bMouseOnVScrollTrack)
                {
                    this.m_bMouseOnVScrollTrack = true;
                    base.Invalidate();
                }
            }
            else if (this.m_bMouseOnVScrollTrack)
            {
                this.m_bMouseOnVScrollTrack = false;
                base.Invalidate();
            }
            if (this.m_rectHScrollTrack.Contains(this.m_ptCurrent) || this.m_bMoveHScroll)
            {
                if (!this.m_bMouseOnHScrollTrack)
                {
                    this.m_bMouseOnHScrollTrack = true;
                    base.Invalidate();
                }
            }
            else if (this.m_bMouseOnHScrollTrack)
            {
                this.m_bMouseOnHScrollTrack = false;
                base.Invalidate();
            }
            if (this.m_bMoveVScroll)
            {
                this.SetVScrollPos(this.m_ptCurrent.Y);
            }
            else if (this.m_bMoveHScroll)
            {
                this.SetHScrollPos(this.m_ptCurrent.X);
            }
            else if (this.m_bRunSelect)
            {
                int temp = this.GetSelectedDataIndex();
                if (temp != -1)
                {
                    if (temp < this._SelectedDataIndex)
                    {
                        this.SelectionEndIndex = this._SelectedDataIndex;
                        this.SelectionStartIndex = temp;
                    }
                    else
                    {
                        this.SelectionStartIndex = this._SelectedDataIndex;
                        this.SelectionEndIndex = temp;
                    }
                }
            }
            base.OnMouseMove(e);
        }

        // Token: 0x06000041 RID: 65 RVA: 0x00002E18 File Offset: 0x00001018
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.Focus();
            if (e.Button == MouseButtons.Left)
            {
                if (this.m_rectVScroll.Contains(this.m_ptCurrent))
                {
                    this.SetVScrollPos(this.m_ptCurrent.Y);
                    this.m_bMoveVScroll = true;
                }
                else if (this.m_rectHScroll.Contains(this.m_ptCurrent))
                {
                    this.SetHScrollPos(this.m_ptCurrent.X);
                    this.m_bMoveHScroll = true;
                }
                else
                {
                    int index = this.GetSelectedDataIndex();
                    if (index != -1)
                    {
                        this.SelectedDataIndex = index;
                        this.SelectionEndIndex = (this.SelectionStartIndex = index);
                        this.m_bRunSelect = true;
                    }
                }
            }
            base.OnMouseDown(e);
        }

        // Token: 0x06000042 RID: 66 RVA: 0x00002EC6 File Offset: 0x000010C6
        protected override void OnMouseUp(MouseEventArgs e)
        {
            this.m_bMoveVScroll = false;
            this.m_bMoveHScroll = false;
            this.m_bMouseOnHScrollTrack = false;
            this.m_bMouseOnVScrollTrack = false;
            this.m_bRunSelect = false;
            base.Invalidate();
            base.OnMouseUp(e);
        }

        // Token: 0x06000043 RID: 67 RVA: 0x00002EF8 File Offset: 0x000010F8
        protected override void OnMouseLeave(EventArgs e)
        {
            this.m_bMouseOnHScrollTrack = false;
            this.m_bMouseOnVScrollTrack = false;
            base.Invalidate();
            base.OnMouseLeave(e);
        }

        // Token: 0x06000044 RID: 68 RVA: 0x00002F18 File Offset: 0x00001118
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (this.m_rectHScroll.Contains(this.m_ptCurrent))
            {
                this.LeftOffset += ((e.Delta > 0) ? 10 : (-10));
            }
            else
            {
                this.TopLineStartIndex += ((e.Delta > 0) ? (-3) : 3);
            }
            base.OnMouseWheel(e);
        }

        // Token: 0x06000045 RID: 69 RVA: 0x00002F78 File Offset: 0x00001178
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (this._ByteData != null)
            {
                this.DrawHex(g);
            }
            this.DrawHead(g);
            this.DrawVScroll(g);
            this.DrawHScroll(g);
            base.OnPaint(e);
        }

        // Token: 0x06000046 RID: 70 RVA: 0x00002FB8 File Offset: 0x000011B8
        protected virtual void Init()
        {
            if (this.Font != null)
            {
                string strText = "BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB";
                this.m_nLinesForDraw = (int)Math.Ceiling((double)(base.Height - this._ScrollWidth) / (double)this.Font.Height) - 1;
                this.m_nCharWidth = TextRenderer.MeasureText(strText, this.Font).Width / strText.Length;
                this.m_nLeftLineOffset = this.m_nCharWidth * 10;
                this.m_nRightLineOffset = this.m_nCharWidth * 51 + this.m_nLeftLineOffset;
                this.m_nCanvsWidth = this.m_nRightLineOffset + 18 * this.m_nCharWidth;
            }
            this.m_nArrHexLeftOffset = new int[16];
            this.m_nArrAscLeftOffset = new int[16];
            for (int i = 0; i < 16; i++)
            {
                this.m_nArrHexLeftOffset[i] = this.m_nLeftLineOffset + this.m_nCharWidth + (i * this.m_nCharWidth * 3 + ((i > 7) ? this.m_nCharWidth : 0));
                this.m_nArrAscLeftOffset[i] = this.m_nRightLineOffset + this.m_nCharWidth + i * this.m_nCharWidth;
            }
        }

        // Token: 0x06000047 RID: 71 RVA: 0x000030D0 File Offset: 0x000012D0
        protected virtual void DrawHead(Graphics g)
        {
            TextRenderer.DrawText(g, "  OFFSET ", this.Font, new Point(this._LeftOffset, 0), this._HeadColor);
            for (int i = 0; i < 16; i++)
            {
                TextRenderer.DrawText(g, i.ToString("X").PadLeft(2, '0'), this.Font, new Point(this.m_nArrHexLeftOffset[i] + this._LeftOffset, 0), this._HeadColor);
            }
            TextRenderer.DrawText(g, "ASCII", this.Font, new Point(this.m_nRightLineOffset + this.m_nCharWidth + this._LeftOffset, 0), this._HeadColor);
            using (Pen p = new Pen(this._HeadLineColor))
            {
                g.DrawLine(p, this.m_nLeftLineOffset + this._LeftOffset, 0, this.m_nLeftLineOffset + this._LeftOffset, base.Height);
                g.DrawLine(p, this.m_nRightLineOffset + this._LeftOffset, 0, this.m_nRightLineOffset + this._LeftOffset, base.Height);
                g.DrawLine(p, 0, this.Font.Height, base.Width - this._ScrollWidth - 1, this.Font.Height);
            }
        }

        // Token: 0x06000048 RID: 72 RVA: 0x00003220 File Offset: 0x00001420
        protected virtual void DrawHex(Graphics g)
        {
            int len = this._TopLineStartIndex + this.m_nLinesForDraw;
            if (len > this.m_nLineCount)
            {
                len = this.m_nLineCount;
            }
            for (int i = this._TopLineStartIndex; i < len; i++)
            {
                string strDraw = (this._StartAddr + i * 16).ToString("X").PadLeft(8, '0') + "  ";
                TextRenderer.DrawText(g, strDraw, this.Font, new Point(this._LeftOffset, (i - this._TopLineStartIndex + 1) * this.Font.Height), this._AddrColor);
                int index = i * 16;
                for (int j = 0; j < 16; j++)
                {
                    Color clrHexForeColor = this._HexForeColor;
                    Color clrHexBackColor = Color.Transparent;
                    Color clrASCIIForeColor = this._ASCIIForeColor;
                    Color clrASCIIBackColor = Color.Transparent;
                    if (index == this._SelectedDataIndex)
                    {
                        clrHexForeColor = this._HexHighForeColor;
                        clrHexBackColor = this._HexHighBackColor;
                        clrASCIIForeColor = this._ASCIIHighForeColor;
                        clrASCIIBackColor = this._ASCIIHighBackColor;
                    }
                    else if (index >= this._SelectionStartIndex && index <= this._SelectionEndIndex)
                    {
                        clrHexForeColor = this._HexSelectedForeColor;
                        clrHexBackColor = this._HexSelectedBackColor;
                        clrASCIIForeColor = this._ASCIISelectedForeColor;
                        clrASCIIBackColor = this._ASCIISelectedBackColor;
                    }
                    TextRenderer.DrawText(g, this._ByteData[index].ToString("X").PadLeft(2, '0'), this.Font, new Point(this.m_nArrHexLeftOffset[j] + this._LeftOffset, (i - this._TopLineStartIndex + 1) * this.Font.Height), clrHexForeColor, clrHexBackColor);
                    TextRenderer.DrawText(g, ((char)((this._ByteData[index] == 0) ? 46 : this._ByteData[index])).ToString(), this.Font, new Point(this.m_nArrAscLeftOffset[j] + this._LeftOffset, (i - this._TopLineStartIndex + 1) * this.Font.Height), clrASCIIForeColor, clrASCIIBackColor);
                    if (++index == this._ByteData.Length)
                    {
                        return;
                    }
                }
            }
        }

        // Token: 0x06000049 RID: 73 RVA: 0x0000341C File Offset: 0x0000161C
        protected virtual void DrawVScroll(Graphics g)
        {
            using (SolidBrush sb = new SolidBrush(this._ScrollBackColor))
            {
                SolidBrush valid_sb = new SolidBrush(Color.LightBlue);
                this.m_rectVScroll = new Rectangle(base.Width - this._ScrollWidth, 0, this._ScrollWidth, base.Height);
                g.FillRectangle(sb, this.m_rectVScroll);
                if (this._ByteData != null)
                {
                    for (int i = 0; i < this.m_nLineCount; i++)
                    {
                        bool high_light = false;
                        for (int j = 0; j < 16; j++)
                        {
                            if (this.ByteData[i * 16 + j] != 255)
                            {
                                high_light = true;
                                break;
                            }
                        }
                        if (high_light)
                        {
                            g.FillRectangle(valid_sb, new Rectangle(this.m_rectVScroll.Left, 0, this._ScrollWidth, 1)
                            {
                                Y = (int)((double)this.m_rectVScroll.Height * ((double)i / (double)this.m_nLineCount)),
                                Height = 1
                            });
                        }
                    }
                    this.m_rectVScrollTrack = new Rectangle(this.m_rectVScroll.Left, 0, this._ScrollWidth, 20);
                    this.m_rectVScrollTrack.Y = (int)((double)this.m_rectVScroll.Height * ((double)this._TopLineStartIndex / (double)this.m_nLineCount));
                    this.m_rectVScrollTrack.Height = (int)Math.Ceiling((double)this.m_rectVScroll.Height * ((double)(this.m_nLinesForDraw - 1) / (double)this.m_nLineCount));
                    if (this.m_rectVScrollTrack.Height > this.m_rectVScroll.Height)
                    {
                        this.m_rectVScrollTrack.Height = 0;
                    }
                    sb.Color = (this.m_bMouseOnVScrollTrack ? this._ScrollHighColor : this._ScrollForeColor);
                    g.FillRectangle(sb, this.m_rectVScrollTrack);
                }
            }
        }

        // Token: 0x0600004A RID: 74 RVA: 0x000035F8 File Offset: 0x000017F8
        protected virtual void DrawHScroll(Graphics g)
        {
        }

        // Token: 0x0600004B RID: 75 RVA: 0x000035FC File Offset: 0x000017FC
        protected virtual void SetVScrollPos(int y)
        {
            int temp = y - this.m_rectVScrollTrack.Height / 2;
            this.TopLineStartIndex = (int)((double)this.m_nLineCount * ((double)temp / (double)this.m_rectVScroll.Height));
        }

        // Token: 0x0600004C RID: 76 RVA: 0x00003638 File Offset: 0x00001838
        protected virtual void SetHScrollPos(int x)
        {
            int temp = x - this.m_rectHScrollTrack.Width / 2;
            this.LeftOffset = -(int)((double)this.m_nCanvsWidth * ((double)temp / (double)this.m_rectHScroll.Width));
        }

        // Token: 0x0600004D RID: 77 RVA: 0x00003674 File Offset: 0x00001874
        protected virtual int GetSelectedDataIndex()
        {
            Point ptVirtual = new Point(this.m_ptCurrent.X + this._LeftOffset, this.m_ptCurrent.Y);
            if (this._ByteData == null)
            {
                return -1;
            }
            int x = 0;
            bool flag = false;
            int y = ptVirtual.Y / this.Font.Height - 1;
            if (ptVirtual.X > this.m_nLeftLineOffset && ptVirtual.X < this.m_nArrHexLeftOffset[1])
            {
                flag = true;
            }
            else if (ptVirtual.X > this.m_nRightLineOffset && ptVirtual.X < this.m_nArrAscLeftOffset[1])
            {
                flag = true;
            }
            else if (ptVirtual.X > this.m_nArrHexLeftOffset[15] && ptVirtual.X < this.m_nRightLineOffset)
            {
                x = 15;
                flag = true;
            }
            else if (ptVirtual.X > this.m_nArrAscLeftOffset[15])
            {
                x = 15;
                flag = true;
            }
            else
            {
                for (int i = 1; i < this.m_nArrHexLeftOffset.Length; i++)
                {
                    if (this.m_nArrHexLeftOffset[i] >= ptVirtual.X)
                    {
                        x = i - 1;
                        flag = true;
                        break;
                    }
                }
                if (!flag)
                {
                    for (int j = 1; j < this.m_nArrAscLeftOffset.Length; j++)
                    {
                        if (this.m_nArrAscLeftOffset[j] >= ptVirtual.X)
                        {
                            x = j - 1;
                            flag = true;
                            break;
                        }
                    }
                }
            }
            if (!flag)
            {
                return -1;
            }
            if (y > this.m_nLinesForDraw - 1)
            {
                y = this.m_nLinesForDraw - 1;
            }
            else if (y < 0)
            {
                y = 0;
            }
            int temp = (this._TopLineStartIndex + y) * 16 + x;
            if (temp < this._ByteData.Length)
            {
                return temp;
            }
            return -1;
        }

        // Token: 0x0600004E RID: 78 RVA: 0x00003804 File Offset: 0x00001A04
        public virtual void BestWidth()
        {
            base.Width = this.m_nCanvsWidth + this._ScrollWidth;
        }

        // Token: 0x0400001B RID: 27
        private byte[] _ByteData;

        // Token: 0x0400001C RID: 28
        private Color _ScrollHighColor = Color.LightGray;

        // Token: 0x0400001D RID: 29
        private Color _ScrollForeColor = Color.Gray;

        // Token: 0x0400001E RID: 30
        private Color _ScrollBackColor = Color.Wheat;

        // Token: 0x0400001F RID: 31
        private Color _AddrColor = Color.Blue;

        // Token: 0x04000020 RID: 32
        private Color _HeadColor = Color.Green;

        // Token: 0x04000021 RID: 33
        private Color _HeadLineColor = Color.Orange;

        // Token: 0x04000022 RID: 34
        private Color _HexForeColor = Color.Black;

        // Token: 0x04000023 RID: 35
        private Color _HexHighForeColor = Color.White;

        // Token: 0x04000024 RID: 36
        private Color _HexHighBackColor = Color.Blue;

        // Token: 0x04000025 RID: 37
        private Color _HexSelectedForeColor = Color.DarkCyan;

        // Token: 0x04000026 RID: 38
        private Color _HexSelectedBackColor = Color.LightGray;

        // Token: 0x04000027 RID: 39
        private Color _ASCIIForeColor = Color.Black;

        // Token: 0x04000028 RID: 40
        private Color _ASCIIHighForeColor = Color.White;

        // Token: 0x04000029 RID: 41
        private Color _ASCIIHighBackColor = Color.Blue;

        // Token: 0x0400002A RID: 42
        private Color _ASCIISelectedForeColor = Color.DarkCyan;

        // Token: 0x0400002B RID: 43
        private Color _ASCIISelectedBackColor = Color.LightGray;

        // Token: 0x0400002C RID: 44
        private int _SelectionStartIndex;

        // Token: 0x0400002D RID: 45
        private int _SelectionEndIndex;

        // Token: 0x0400002E RID: 46
        private int _SelectedDataIndex;

        // Token: 0x0400002F RID: 47
        private int _StartAddr;

        // Token: 0x04000030 RID: 48
        private int _ScrollWidth = 5;

        // Token: 0x04000031 RID: 49
        private int _TopLineStartIndex;

        // Token: 0x04000032 RID: 50
        private int _LeftOffset;

        // Token: 0x04000033 RID: 51
        protected int m_nCanvsWidth;

        // Token: 0x04000034 RID: 52
        protected int m_nCharWidth;

        // Token: 0x04000035 RID: 53
        protected int m_nLineCount;

        // Token: 0x04000036 RID: 54
        protected int m_nLinesForDraw;

        // Token: 0x04000037 RID: 55
        protected int m_nLeftLineOffset;

        // Token: 0x04000038 RID: 56
        protected int m_nRightLineOffset;

        // Token: 0x04000039 RID: 57
        protected int[] m_nArrHexLeftOffset;

        // Token: 0x0400003A RID: 58
        protected int[] m_nArrAscLeftOffset;

        // Token: 0x0400003B RID: 59
        protected bool m_bMouseOnVScrollTrack;

        // Token: 0x0400003C RID: 60
        protected bool m_bMouseOnHScrollTrack;

        // Token: 0x0400003D RID: 61
        protected bool m_bMoveVScroll;

        // Token: 0x0400003E RID: 62
        protected bool m_bMoveHScroll;

        // Token: 0x0400003F RID: 63
        protected bool m_bRunSelect;

        // Token: 0x04000040 RID: 64
        protected Point m_ptCurrent;

        // Token: 0x04000041 RID: 65
        private Rectangle m_rectVScroll;

        // Token: 0x04000042 RID: 66
        private Rectangle m_rectVScrollTrack;

        // Token: 0x04000043 RID: 67
        private Rectangle m_rectHScroll;

        // Token: 0x04000044 RID: 68
        private Rectangle m_rectHScrollTrack;
    }
}
