using System;
using System.Windows.Forms;

namespace G_Writer
{
    // Token: 0x02000009 RID: 9
    internal static class Program
    {
        // Token: 0x060000BA RID: 186 RVA: 0x0000B526 File Offset: 0x00009726
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Main());
        }
    }
}
