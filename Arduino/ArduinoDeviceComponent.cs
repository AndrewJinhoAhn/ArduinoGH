using Grasshopper.Kernel;
using System;

namespace Arduino
{
    public class ArduinoDeviceComponent : GH_Component
    {
        private ArduinoConnection _conn;

        public ArduinoDeviceComponent()
          : base("Arduino Device", "Arduino",
              "Opens a serial connection to an Arduino and assigns its role (I/O or Stepper).",
              "Appendage", "Arduino")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddBooleanParameter("Connect", "On", "Open the connection", GH_ParamAccess.item, false);
            pManager.AddTextParameter("Port", "Port", "Serial port, e.g. COM3", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Baud", "Baud", "Baud rate", GH_ParamAccess.item, 115200);
            pManager.AddBooleanParameter("Stepper Mode", "Stepper", "true = stepper board, false = I/O board", GH_ParamAccess.item, false);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "Dev", "Wire this into I/O or Stepper components", GH_ParamAccess.item);
            pManager.AddTextParameter("Status", "Status", "Connection status / device ID / mode", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string port = null;
            int baud = 115200;
            bool connect = false;
            bool stepperMode = false;

            DA.GetData(0, ref connect);
            if (!DA.GetData(1, ref port)) return;
            DA.GetData(2, ref baud);
            DA.GetData(3, ref stepperMode);

            // disconnect requested
            if (!connect)
            {
                if (_conn != null) { _conn.Close(); _conn = null; }
                DA.SetData(0, null);
                DA.SetData(1, "Disconnected");
                return;
            }

            // clean up the existing connection if the port changed or dropped
            if (_conn != null && (!_conn.IsOpen || _conn.PortName != port))
            {
                _conn.Close();
                _conn = null;
            }

            // open a new connection if needed
            if (_conn == null)
            {
                try
                {
                    _conn = new ArduinoConnection(port, baud);
                    _conn.Open();
                }
                catch (Exception ex)
                {
                    _conn = null;
                    AddRuntimeMessage(GH_RuntimeMessageLevel.Error, ex.Message);
                    DA.SetData(0, null);
                    DA.SetData(1, "Error: " + ex.Message);
                    return;
                }
            }

            // Set role (mode): send MODE to the board if the toggle changed or does not match yet
            string desired = stepperMode ? "STEP" : "IO";
            if (_conn.Mode != desired)
                _conn.SetMode(desired);

            DA.SetData(0, _conn);
            DA.SetData(1, "Connected " + port + " : " + (_conn.DeviceId ?? "") + " [" + _conn.Mode + "]");
        }

        // clean up the port when the component is removed / the document closes
        public override void RemovedFromDocument(GH_Document document)
        {
            if (_conn != null) { _conn.Close(); _conn = null; }
            base.RemovedFromDocument(document);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("Arduino.png");
        public override Guid ComponentGuid => new Guid("951f01fb-0da1-4099-9cc0-f171b2e48875");
    }
}