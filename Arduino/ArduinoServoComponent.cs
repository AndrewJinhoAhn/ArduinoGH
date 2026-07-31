using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using System;

namespace Arduino
{
    public class ArduinoServoComponent : GH_Component
    {
        public ArduinoServoComponent()
          : base("Arduino Servo", "Servo",
              "Drives a hobby servo on a pin (2-13). Angle 0-180.",
              "Appendage", "Arduino")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "Dev", "Arduino connection from the Device component", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Pin", "Pin", "Servo signal pin (2-13)", GH_ParamAccess.item, 9);
            pManager.AddIntegerParameter("Angle", "Angle", "Angle 0-180", GH_ParamAccess.item, 90);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("OK", "OK", "True if the Arduino acknowledged", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            object obj = null;
            int pin = 9;
            int angle = 90;
            if (!DA.GetData(0, ref obj)) return;
            DA.GetData(1, ref pin);
            DA.GetData(2, ref angle);
            angle = Math.Max(0, Math.Min(180, angle));   // clamp 0-180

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

            string reply = conn.SendCommand("SV," + pin + "," + angle);
            DA.SetData(0, reply == "OK");
            if (reply != "OK")
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Reply: " + (reply ?? "(timeout)"));
        }

        public override GH_Exposure Exposure => GH_Exposure.tertiary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("Servo.png");
        public override Guid ComponentGuid => new Guid("5f719360-4c6e-4a35-8a08-b13e4a9c7d53");
    }
}