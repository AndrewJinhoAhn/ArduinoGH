using System;
using System.IO.Ports;
using System.Threading;

namespace Arduino
{
    public class ArduinoConnection
    {
        private readonly SerialPort _port;
        private readonly object _lock = new object();

        public string PortName { get; }
        public string DeviceId { get; private set; }
        public string Mode { get; set; }
        public bool IsOpen => _port != null && _port.IsOpen;

        public ArduinoConnection(string portName, int baud)
        {
            PortName = portName;
            _port = new SerialPort(portName, baud)
            {
                NewLine = "\n",
                ReadTimeout = 500,
                WriteTimeout = 500,
                DtrEnable = true
            };
        }

        public void Open()
        {
            _port.Open();
            Thread.Sleep(2000);       // wait for auto-reset boot (~2s)
            _port.DiscardInBuffer();
            DeviceId = SendCommand("ID?");   // WHOAMI
        }

        // Send one command and read one reply line; lock to share the port.
        public string SendCommand(string cmd)
        {
            lock (_lock)
            {
                if (!IsOpen) return null;
                try
                {
                    _port.DiscardInBuffer();
                    _port.WriteLine(cmd);
                    return _port.ReadLine().Trim();
                }
                catch (TimeoutException)
                {
                    return null;
                }
            }
        }

        public bool SetMode(string mode)   // "IO" or "STEP"
        {
            string r = SendCommand("MODE," + mode);
            Mode = mode;
            return r == "OK";
        }

        public void Close()
        {
            try { if (_port.IsOpen) _port.Close(); } catch { }
            _port.Dispose();
        }
    }
}