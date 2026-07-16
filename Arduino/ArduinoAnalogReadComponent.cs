using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using System;

namespace Arduino
{
    public class ArduinoAnalogReadComponent : GH_Component
    {
        public ArduinoAnalogReadComponent()
          : base("Arduino Analog Read", "AnalogRead",
              "Reads an analog pin (A0-A5). Returns 0-1023.",
              "Appendage", "Arduino")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "D", "Arduino connection from the Device component", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Pin", "P", "Analog pin (0 = A0 ... 5 = A5)", GH_ParamAccess.item, 0);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddIntegerParameter("Value", "V", "Analog reading (0-1023)", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            object obj = null;
            int pin = 0;

            if (!DA.GetData(0, ref obj)) return;
            DA.GetData(1, ref pin);

            // 제네릭 입력에서 ArduinoConnection 꺼내기 (GH가 래핑했을 수 있어 둘 다 대응)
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

            string reply = conn.SendCommand("AR," + pin);   // 예: "AR,0"
            // 기대 응답: AR,<pin>,<value>
            if (reply != null && reply.StartsWith("AR,"))
            {
                string[] parts = reply.Split(',');
                if (parts.Length >= 3 && int.TryParse(parts[2], out int value))
                {
                    DA.SetData(0, value);
                    return;
                }
            }
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Bad reply: " + (reply ?? "(timeout)"));
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("AnalogRead.png");
        public override Guid ComponentGuid => new Guid("6b1f2c9a-3d47-4e8b-9c05-7a2e1f0d4b83");
    }
}