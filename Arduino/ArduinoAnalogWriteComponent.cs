using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using System;

namespace Arduino
{
    public class ArduinoAnalogWriteComponent : GH_Component
    {
        public ArduinoAnalogWriteComponent()
          : base("Arduino Analog Write", "AnalogWrite",
              "Writes a PWM value (0-255) to a PWM-capable pin (3,5,6,9,10,11 on Uno).",
              "Appendage", "Arduino")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "Dev", "Arduino connection from the Device component", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Pin", "Pin", "PWM pin (3,5,6,9,10,11 on Uno)", GH_ParamAccess.item, 9);
            pManager.AddIntegerParameter("Value", "Value", "PWM value 0-255", GH_ParamAccess.item, 0);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("OK", "OK", "True if the Arduino acknowledged", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            object obj = null;
            int pin = 9;
            int value = 0;
            if (!DA.GetData(0, ref obj)) return;
            DA.GetData(1, ref pin);
            DA.GetData(2, ref value);
            value = Math.Max(0, Math.Min(255, value));   // clamp 0-255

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

            string reply = conn.SendCommand("AW," + pin + "," + value);
            DA.SetData(0, reply == "OK");
            if (reply != "OK")
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Reply: " + (reply ?? "(timeout)"));
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("AnalogWrite.png");
        public override Guid ComponentGuid => new Guid("4e60825f-3b5d-4f24-c9e7-a02d3f8b6c42");
    }
}