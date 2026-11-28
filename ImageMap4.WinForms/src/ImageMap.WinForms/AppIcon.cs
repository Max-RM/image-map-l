using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ImageMap.WinForms
{
    internal static class AppIcon
    {
        public static void Apply(Form form)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icon.ico");
                if (File.Exists(path))
                    form.Icon = new Icon(path);
                else if (Icon.ExtractAssociatedIcon(Application.ExecutablePath) is Icon extracted)
                    form.Icon = extracted;
            }
            catch (IOException)
            {
            }
            catch (ArgumentException)
            {
            }
        }
    }
}
