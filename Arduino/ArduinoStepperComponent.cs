using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using System;

namespace Arduino
{
    public class ArduinoStepperComponent : GH_Component
    {
        public ArduinoStepperComponent()
          : base("Arduino Stepper", "Stepper",
              "Drives one stepper (STEP/DIR/EN) to an absolute target with trapezoidal accel via the AppendageStepper firmware.",
              "Appendage", "Arduino")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "Dev", "Connection from the Device component", GH_ParamAccess.item);
            pManager.AddIntegerParameter("EN Pin", "EnPin", "Arduino pin wired to driver EN", GH_ParamAccess.item);
            pManager.AddIntegerParameter("STEP Pin", "StepPin", "Arduino pin wired to driver STEP", GH_ParamAccess.item);
            pManager.AddIntegerParameter("DIR Pin", "DirPin", "Arduino pin wired to driver DIR", GH_ParamAccess.item);
            pManager.AddBooleanParameter("EN Value", "En", "Energize Motor(Value may be flipped depending on the driver)", GH_ParamAccess.item, false);
            pManager.AddIntegerParameter("Target", "Target", "Absolute target position in steps", GH_ParamAccess.item, 0);
            pManager.AddBooleanParameter("DIR Value", "Dir", "Rotation direction", GH_ParamAccess.item, true);
            pManager.AddIntegerParameter("Speed", "Speed", "Max speed in steps/s", GH_ParamAccess.item, 1000);
            pManager.AddIntegerParameter("Accel", "Accel", "Acceleration in steps/s²", GH_ParamAccess.item, 2000);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("OK", "OK", "True if the board acknowledged", GH_ParamAccess.item);
            //pManager.AddIntegerParameter("Position", "Pos", "Current position (steps) reported by the board", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            object obj = null;
            int dirPin = 0, stepPin = 0, enPin = 0, target = 0, speed = 1000, accel = 2000;
            bool dirVal = true, enVal = false;

            if (!DA.GetData(0, ref obj)) return;      // Connection
            if (!DA.GetData(1, ref enPin)) return;    // EN Pin
            if (!DA.GetData(2, ref stepPin)) return;  // STEP Pin
            if (!DA.GetData(3, ref dirPin)) return;   // DIR Pin
            DA.GetData(4, ref enVal);                 // EN Value
            DA.GetData(5, ref target);                // Target
            DA.GetData(6, ref dirVal);                // DIR Value
            DA.GetData(7, ref speed);                 // Speed
            DA.GetData(8, ref accel);                 // Accel

            ArduinoConnection conn = obj as ArduinoConnection;
            if (conn == null && obj is GH_ObjectWrapper w) conn = w.Value as ArduinoConnection;
            if (conn == null || !conn.IsOpen)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No open Arduino connection.");
                return;
            }

            if (conn.Mode != "STEP")
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Device is not in Stepper mode. Set the Device's \"Stepper Mode\" to true.");
                return;
            }

            // MV,<dirPin>,<stepPin>,<enPin>,<dirVal>,<target>,<speed>,<accel>,<enVal>
            string cmd = "MV," + dirPin + "," + stepPin + "," + enPin + "," +
                         (dirVal ? 1 : 0) + "," + target + "," + speed + "," + accel + "," + (enVal ? 1 : 0);
            string reply = conn.SendCommand(cmd);
            DA.SetData(0, reply == "OK");
            if (reply != "OK")
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Reply: " + (reply ?? "(timeout)"));

            // get currnet position: POS,<stepPin> -> POS,<stepPin>,<pos>
            //string pos = conn.SendCommand("POS," + stepPin);
            //if (pos != null && pos.StartsWith("POS,"))
            //{
            //    string[] parts = pos.Split(',');
            //    if (parts.Length >= 3 && int.TryParse(parts[2], out int p))
            //        DA.SetData(1, p);
            //}
        }

        public override GH_Exposure Exposure => GH_Exposure.tertiary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("Stepper.png");
        public override Guid ComponentGuid => new Guid("7a2c4e60-8b1d-4f39-a5c7-1e3f9b2d6a48");
    }
}