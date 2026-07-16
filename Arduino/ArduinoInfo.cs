using Grasshopper;
using Grasshopper.Kernel;
using System;
using System.Drawing;

namespace Arduino
{
    public class ArduinoInfo : GH_AssemblyInfo
    {
        public override string Name => "Arduino";

        //Return a 24x24 pixel bitmap to represent this GHA library.
        public override Bitmap Icon => null;

        //Return a short string describing the purpose of this GHA library.
        public override string Description => "";

        public override Guid Id => new Guid("61a4d3a9-1a2a-4b4f-89de-b5c4b5dd2a27");

        //Return a string identifying you or your company.
        public override string AuthorName => "";

        //Return a string representing your preferred contact details.
        public override string AuthorContact => "";

        //Return a string representing the version.  This returns the same version as the assembly.
        public override string AssemblyVersion => GetType().Assembly.GetName().Version.ToString();
    }
}