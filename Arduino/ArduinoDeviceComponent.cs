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
            pManager.AddTextParameter("Port", "P", "Serial port, e.g. COM3", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Baud", "B", "Baud rate", GH_ParamAccess.item, 115200);
            pManager.AddBooleanParameter("Connect", "C", "Open the connection", GH_ParamAccess.item, false);
            pManager.AddBooleanParameter("Stepper Mode", "SM", "true = stepper board, false = I/O board", GH_ParamAccess.item, false);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddGenericParameter("Connection", "D", "Wire this into I/O or Stepper components", GH_ParamAccess.item);
            pManager.AddTextParameter("Status", "S", "Connection status / device ID / mode", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string port = null;
            int baud = 115200;
            bool connect = false;
            bool stepperMode = false;

            if (!DA.GetData(0, ref port)) return;
            DA.GetData(1, ref baud);
            DA.GetData(2, ref connect);
            DA.GetData(3, ref stepperMode);

            // 연결 해제 요청
            if (!connect)
            {
                if (_conn != null) { _conn.Close(); _conn = null; }
                DA.SetData(0, null);
                DA.SetData(1, "Disconnected");
                return;
            }

            // 포트가 바뀌었거나 끊겼으면 기존 것 정리
            if (_conn != null && (!_conn.IsOpen || _conn.PortName != port))
            {
                _conn.Close();
                _conn = null;
            }

            // 필요하면 새로 연결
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

            // 역할(모드) 설정: 불이 바뀌었거나 아직 안 맞으면 보드에 MODE 전송
            string desired = stepperMode ? "STEP" : "IO";
            if (_conn.Mode != desired)
                _conn.SetMode(desired);

            DA.SetData(0, _conn);
            DA.SetData(1, "Connected " + port + " : " + (_conn.DeviceId ?? "") + " [" + _conn.Mode + "]");
        }

        // 컴포넌트 삭제/문서 닫힐 때 포트 정리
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