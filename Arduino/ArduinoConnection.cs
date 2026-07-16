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
            Thread.Sleep(2000);       // auto-reset 부팅 대기 (~2초)
            _port.DiscardInBuffer();
            DeviceId = SendCommand("ID?");   // WHOAMI
        }

        // 명령 한 줄 보내고 응답 한 줄 받기. 포트 공유 위해 lock.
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

        public bool SetMode(string mode)   // "IO" 또는 "STEP"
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