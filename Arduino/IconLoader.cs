using System.Drawing;
using System.Reflection;

namespace Arduino
{
    internal static class IconLoader
    {
        public static Bitmap Get(string fileName)   // e.g. "AnalogRead.png"
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var s = asm.GetManifestResourceStream("Arduino.Resources." + fileName))
                return s == null ? null : new Bitmap(s);
        }
    }
}