using System;
using System.Diagnostics;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Reflection;
using System.Threading;
using Grasshopper.Kernel;

namespace Arduino
{
    /// <summary>
    /// Flashes the bundled AppendageUnified firmware onto an Arduino.
    /// The firmware binaries and the upload tools (avrdude, dfu-util) are embedded in this
    /// assembly and extracted to a temp folder at flash time - no separate install needed.
    ///   Board 0 = R3  (AVR / ATmega328P)      -> avrdude
    ///   Board 1 = R4  (Renesas RA4M1, Minima/WiFi) -> 1200bps touch, then dfu-util
    /// </summary>
    public class ArduinoFirmataFlasherComponent : GH_Component
    {
        public ArduinoFirmataFlasherComponent()
          : base("Firmata Flasher", "Flasher",
              "Flashes the Appendage firmware onto an Arduino (R3 or R4). Bundles the upload tools - no Arduino IDE required.",
              "Appendage", "Arduino")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("Port", "Port", "Serial port of the board, e.g. COM3.", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Board", "Board", "0 = R3 (AVR Uno/Nano), 1 = R4 (Renesas, Minima/WiFi).", GH_ParamAccess.item, 0);
            pManager.AddBooleanParameter("Flash", "Flash", "Button: flash the firmware.", GH_ParamAccess.item, false);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("OK", "OK", "True if flashing succeeded.", GH_ParamAccess.item);
            pManager.AddTextParameter("Log", "Log", "Uploader output / status.", GH_ParamAccess.item);
        }

        // Flash runs on a background thread so the "Flashing..." status can render live.
        private bool _lastFlash;
        private volatile bool _flashing;
        private bool _hasResult;
        private bool _ok;
        private string _log = "";

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string port = null;
            int board = 0;
            bool flash = false;
            if (!DA.GetData(0, ref port)) { AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No port."); return; }
            DA.GetData(1, ref board);
            DA.GetData(2, ref flash);

            bool rising = flash && !_lastFlash;   // works for button (pulse) and toggle (edge)
            _lastFlash = flash;

            if (_flashing) { Message = "Flashing..."; return; }

            if (rising)
            {
                _flashing = true;
                _hasResult = false;
                Message = "Flashing...";
                string p = port.Trim();
                int b = board;
                var doc = OnPingDocument();
                System.Threading.Tasks.Task.Run(() =>
                {
                    bool ok; string log;
                    try { ok = (b == 1) ? FlashR4(p, out log) : FlashR3(p, out log); }
                    catch (Exception ex) { ok = false; log = "Error: " + ex.Message; }
                    _ok = ok; _log = log; _hasResult = true; _flashing = false;
                    if (doc != null) doc.ScheduleSolution(1, d => ExpireSolution(false));
                });
                return;
            }

            if (_hasResult)
            {
                Message = _ok ? "Done" : "Failed";
                DA.SetData(0, _ok);
                DA.SetData(1, _log);
                if (!_ok) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Flash failed - see Log.");
            }
        }

        // ---- R3: avrdude ----
        private bool FlashR3(string port, out string log)
        {
            string dir = ExtractDir();
            string avrdude = Path.Combine(dir, "avrdude.exe");
            string conf = Path.Combine(dir, "avrdude.conf");
            string hex = Path.Combine(dir, "AppendageUnified_R3.hex");
            string args = "-C \"" + conf + "\" -patmega328p -carduino -P" + port +
                          " -b115200 -D -Uflash:w:\"" + hex + "\":i";
            int code = Run(avrdude, args, 60000, out string outp);
            log = outp;
            return code == 0;
        }

        // ---- R4: 1200bps touch -> dfu-util ----
        private bool FlashR4(string port, out string log)
        {
            string dir = ExtractDir();
            string dfu = Path.Combine(dir, "dfu-util.exe");
            string bin = Path.Combine(dir, "AppendageUnified_R4.bin");

            // reboot into the DFU bootloader
            try
            {
                using (var sp = new SerialPort(port, 1200)) { sp.Open(); sp.DtrEnable = false; Thread.Sleep(100); sp.Close(); }
            }
            catch { /* may already be in bootloader */ }
            Thread.Sleep(3000);   // wait for DFU device to enumerate

            // -d 2341: matches both Minima (pid 0369) and WiFi (pid 006D) bootloaders
            string args = "-d 2341: -a 0 -D \"" + bin + "\" -R";
            int code = Run(dfu, args, 60000, out string outp);
            log = outp;
            return code == 0;
        }

        // ---- helpers ----
        private static string ExtractDir()
        {
            string dir = Path.Combine(Path.GetTempPath(), "AppendageFlasher");
            Directory.CreateDirectory(dir);
            foreach (var f in new[] { "avrdude.exe", "avrdude.conf", "dfu-util.exe",
                                      "AppendageUnified_R3.hex", "AppendageUnified_R4.bin" })
                ExtractResource(f, Path.Combine(dir, f));
            return dir;
        }

        private static void ExtractResource(string fileName, string dest)
        {
            var asm = Assembly.GetExecutingAssembly();
            string name = asm.GetManifestResourceNames()
                             .FirstOrDefault(n => n.EndsWith("." + fileName, StringComparison.OrdinalIgnoreCase));
            if (name == null) throw new FileNotFoundException("Embedded resource not found: " + fileName);
            using (var s = asm.GetManifestResourceStream(name))
            using (var f = File.Create(dest))
                s.CopyTo(f);
        }

        private static int Run(string exe, string args, int timeoutMs, out string output)
        {
            var psi = new ProcessStartInfo(exe, args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (var p = Process.Start(psi))
            {
                string o = p.StandardOutput.ReadToEnd();
                string e = p.StandardError.ReadToEnd();
                if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } output = "Timed out.\n" + o + e; return -1; }
                output = (o + e).Trim();
                return p.ExitCode;
            }
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("FlasherArduino.png");
        public override Guid ComponentGuid => new Guid("792323d9-4de6-4a8c-991e-1e341816e2fa");
    }
}
