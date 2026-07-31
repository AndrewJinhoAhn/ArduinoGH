using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using System;

namespace Arduino
{
    public class ArduinoDigitalWriteComponent : GH_Component
    {
        public ArduinoDigitalWriteComponent()
          : base("Arduino Digital Write", "DigitalWrite",
              "Sets a digital pin HIGH or LOW.",
              "Appendage", "Arduino")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "Dev", "Arduino connection from the Device component", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Pin", "Pin", "Digital pin number", GH_ParamAccess.item, 13);
            pManager.AddBooleanParameter("State", "State", "true = HIGH, false = LOW", GH_ParamAccess.item, false);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("OK", "OK", "True if the Arduino acknowledged", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            object obj = null;
            int pin = 13;
            bool state = false;
            if (!DA.GetData(0, ref obj)) return;
            DA.GetData(1, ref pin);
            DA.GetData(2, ref state);

            ArduinoConnection conn = obj as ArduinoConnection;
            if (conn == null && obj is GH_ObjectWrapper w) conn = w.Value as ArduinoConnection;
            if (conn == null || !conn.IsOpen)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No open Arduino connection.");
                return;
            }

            if (conn.Mode != "IO")
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Device is not in IO mode. Set the Device's \"Stepper Mode\" to false.");
                return;
            }

            string reply = conn.SendCommand("DW," + pin + "," + (state ? 1 : 0));
            DA.SetData(0, reply == "OK");
            if (reply != "OK")
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Reply: " + (reply ?? "(timeout)"));
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("DigitalWrite.png");
        public override Guid ComponentGuid => new Guid("3d5f7b91-2a4c-4e13-b8d6-9f1c2e7a5b31");
    }
}