using System;
using System.CodeDom.Compiler;
using System.Configuration;
using System.Runtime.CompilerServices;

namespace G_Writer.Properties
{
    // Token: 0x02000010 RID: 16
    [CompilerGenerated]
    [GeneratedCode("Microsoft.VisualStudio.Editors.SettingsDesigner.SettingsSingleFileGenerator", "11.0.0.0")]
    internal sealed partial class Settings : ApplicationSettingsBase
    {
        // Token: 0x17000026 RID: 38
        // (get) Token: 0x0600016E RID: 366 RVA: 0x00012F10 File Offset: 0x00011110
        public static Settings Default
        {
            get
            {
                return Settings.defaultInstance;
            }
        }

        // Token: 0x0400019C RID: 412
        private static Settings defaultInstance = (Settings)SettingsBase.Synchronized(new Settings());
    }
}
