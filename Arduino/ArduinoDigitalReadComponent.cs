using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using System;

namespace Arduino
{
    public class ArduinoDigitalReadComponent : GH_Component
    {
        public ArduinoDigitalReadComponent()
          : base("Arduino Digital Read", "DigitalRead",
              "Reads a digital pin. Returns true/false.",
              "Appendage", "Arduino")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "Dev", "Arduino connection from the Device component", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Pin", "Pin", "Digital pin number", GH_ParamAccess.item, 2);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("State", "State", "Pin state (true = HIGH)", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            object obj = null;
            int pin = 2;
            if (!DA.GetData(0, ref obj)) return;
            DA.GetData(1, ref pin);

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

            string reply = conn.SendCommand("DR," + pin);   // expect: DR,<pin>,<0|1>
            if (reply != null && reply.StartsWith("DR,"))
            {
                string[] parts = reply.Split(',');
                if (parts.Length >= 3 && int.TryParse(parts[2], out int v))
                {
                    DA.SetData(0, v != 0);
                    return;
                }
            }
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Bad reply: " + (reply ?? "(timeout)"));
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("DigitalRead.png");
        public override Guid ComponentGuid => new Guid("2c4e6a80-1f3b-4d92-a7c5-8e0b1d6f4a20");
    }
}