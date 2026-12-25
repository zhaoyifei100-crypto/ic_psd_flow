using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Reflection;
using System.Windows.Forms.Design;

namespace G_Writer
{
    // Token: 0x02000005 RID: 5
    internal class HexBoxDesigner : ControlDesigner
    {
        // Token: 0x1700001A RID: 26
        // (get) Token: 0x0600004F RID: 79 RVA: 0x00003819 File Offset: 0x00001A19
        public override DesignerVerbCollection Verbs
        {
            get
            {
                return new DesignerVerbCollection(new DesignerVerb[]
                {
                    new DesignerVerb("&BestWidth", new EventHandler(this.OnBestWidth))
                });
            }
        }

        // Token: 0x06000050 RID: 80 RVA: 0x00003840 File Offset: 0x00001A40
        private void OnBestWidth(object sender, EventArgs e)
        {
            int w = (int)typeof(HexBox).GetField("m_nCanvsWidth", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(this.Control);
            w += ((HexBox)this.Control).ScrollWidth;
            TypeDescriptor.GetProperties(this.Control.GetType())["Width"].SetValue(this.Control, w);
        }
    }
}
