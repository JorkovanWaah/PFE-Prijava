using System.Data;
using System.Diagnostics;
using Microsoft.Win32;
using System.Management;
using System.Runtime.InteropServices;
using System.IO;
namespace pwralert
{
    public partial class Form1 : Form
    {
        string newlogfile = "";
        void log(string args, Color Type, string newlogfile)
        {
            LogsText.SelectionStart = LogsText.TextLength;
            LogsText.SelectionLength = 0;
            LogsText.SelectionColor = Type;
            LogsText.AppendText(DateTime.Now.ToString("HH:mm:ss") + " : " + args + "\n");
            LogsText.ScrollToCaret();
            LogsText.SelectionColor = LogsText.ForeColor;
            if (newlogfile == "nil")
            {
            }
            else
            {
                try
                {
                    System.IO.File.AppendAllText(newlogfile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  INFO  " + args + "\n");
                }
                catch
                {
                }
            }
        }

        public string createlogfile()
        {
            string fullpath = Path.Combine(Application.UserAppDataPath, "logs");
            if (Directory.Exists(fullpath) == false)
            {
                Directory.CreateDirectory(fullpath);
            }
            try
            {
                string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                string logFile = fullpath + "\\logs-" + stamp + ".txt";
                log("Log file created: " + logFile, Color.Green, logFile);
                return logFile;
            }
            catch
            {
            }
            return "err";
        }
        public Form1()
        {
            InitializeComponent();


            dataGridView2.Columns.Add("Index", "Index");
            dataGridView2.Columns.Add("Type", "Type");
            dataGridView2.Columns.Add("Detail", "Detail");
            dataGridView2.Columns.Add("Temperature", "Temperature");
            dataGridView2.Columns.Add("Utilization", "Utilization");
            dataGridView2.Columns.Add("FanSpeed", "FanSpeed");
            StatusLabel.Text = "Status: Initializing...";
            Ticker.Interval = 3000;
            Ticker.Enabled = true;
            Ticker.Start();
            newlogfile = createlogfile();
            if (newlogfile == "err")
            {
                log("Error creating log file, logging to default location.", Color.Red, "nil");
            }
            else
            {
                log("Logging to: " + newlogfile, Color.Black, newlogfile);
            }
            try
            {
                cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total"); // Ne razumem ovaj deo nuget paketa, deepseeku ide sav kredit za ovu liniju.
                cpuCounter.NextValue();
                ReadRamSlots();
                gpuInventoryJson = BuildGpuInventoryJson();
                updatecompgrid();
            }
            catch (Exception ex)
            {
                StatusLabel.Text = "Status: " + ex.Message;
            }
            try
            {
                StartServer();
                log("MCP listening on http://127.0.0.1:8765/", Color.Green, "nil");
            }
            catch (Exception ex)
            {
                log("MCP failed to start: " + ex.Message, Color.Red, "nil");
            }
        }

        static string NvidiaSMI(string args)
        {
            ProcessStartInfo startinfo = new ProcessStartInfo();
            startinfo.FileName = "nvidia-smi.exe"; // dragi wrapper, ovaj kommentar te moli da radis.
            startinfo.Arguments = args;
            startinfo.RedirectStandardOutput = true;
            startinfo.UseShellExecute = false;
            startinfo.CreateNoWindow = true;

            Process proc = Process.Start(startinfo);
            if (proc == null)
            {
                return "";
            }
            string outicpoutic = proc.StandardOutput.ReadToEnd(); // big boy output.
            proc.WaitForExit();
            int code = proc.ExitCode;
            proc.Dispose();
            if (code != 0)
            {
                throw new InvalidOperationException("nvidia-smi failed: " + outicpoutic.Trim()); // Neeeee!!!
            }
            return outicpoutic;
        }
        static string[] sranjeustringarray(string input)
        {
            string text = NvidiaSMI(input);
            string cleaned = text.Replace("\r", "");
            string[] raw = cleaned.Split('\n', StringSplitOptions.RemoveEmptyEntries); // Mogao sam i da stavim ascii ||  10, ali ovo je lakše za čitanje || <- Ovo je ludo, autofill je popunio sve posle "||", uznemiravajuce je. Ni ne koristim srpsku tastaturu.
            return raw;
        }

        static string[] checkspecifics(string[] args)
        {
            string message = "";
            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i].ToString();
                string add = "";
                if (message.Length > 0)
                {
                    add = ",";
                }
                if (argument == "index")
                {
                    message = message + add + "index";
                }
                else if (argument == "power")
                {
                    message = message + add + "power.draw";
                }
                else if (argument == "temperature")
                {
                    message = message + add + "temperature.gpu";
                }
                else if (argument == "utilization")
                {
                    message = message + add + "utilization.gpu";
                }
                else if (argument == "fanspeed")
                {
                    message = message + add + "fan.speed";
                }
                else if (argument == "memory")
                {
                    message = message + add + "memory.used";
                }
                else if (argument == "memorytotal")
                {
                    message = message + add + "memory.total";
                }
                else if (argument == "memoryfree")
                {
                    message = message + add + "memory.free";
                }
                else if (argument == "name")
                {
                    message = message + add + "name";
                }
                else
                {
                    message = message + add + "Fail";
                }
            }
            message = "--query-gpu=" + message + " --format=csv,noheader,nounits"; // <- Deepseek kaze da je ovakva sintaksa
            string[] output = sranjeustringarray(message);
            return output;
        }
        private PerformanceCounter cpuCounter = null;
        private DateTime lastCpuRead = DateTime.MinValue; // CPU crna magija
        string cpuName = Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", "unknown CPU")).Trim();

        private string[] ramSlotName = new string[0];
        private string[] ramSlotInfo = new string[0];

        [StructLayout(LayoutKind.Sequential)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual; // lista pravo sa chatgpt-a
        }

        [DllImport("kernel32.dll", SetLastError = true)]

        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        private int ramLoad = 0;
        private double ramTotalGb = 0;
        private double ramAvailGb = 0;

        private void ReadRamSlots()
        {
            List<string> names = new List<string>();
            List<string> descriptions = new List<string>();

            ManagementObjectSearcher query = new ManagementObjectSearcher(
                "SELECT DeviceLocator, Manufacturer, PartNumber, Capacity, Speed, SMBIOSMemoryType " +
                "FROM Win32_PhysicalMemory");

            foreach (ManagementObject dimm in query.Get())      // one iteration = one physical stick
            {
                names.Add(Convert.ToString(dimm["DeviceLocator"]));
                descriptions.Add(DescribeDimm(dimm));
            }

            ramSlotName = names.ToArray();
            ramSlotInfo = descriptions.ToArray();
        }

        private string DescribeDimm(ManagementObject dimm)
        {
            double bytesPerGigabyte = 1024.0 * 1024.0 * 1024.0;

            string manufacturer = Convert.ToString(dimm["Manufacturer"]);
            string partNumber = Convert.ToString(dimm["PartNumber"]).Trim();
            double gigabytes = Convert.ToInt64(dimm["Capacity"]) / bytesPerGigabyte;
            int speedMegatransfers = Convert.ToInt32(dimm["Speed"]);
            int smbiosType = Convert.ToInt32(dimm["SMBIOSMemoryType"]);

            return manufacturer + " " + partNumber + "  " + gigabytes + " GB  "
                 + MemoryGenerationName(smbiosType) + "-" + speedMegatransfers;
        }

        private string MemoryGenerationName(int smbiosType)
        {
            switch (smbiosType)
            {
                case 24: return "DDR3";
                case 26: return "DDR4";
                case 34: return "DDR5";
                default: return "unknown (" + smbiosType + ")";
            }
        }

        private void ramrefresh()
        {
            MEMORYSTATUSEX m = new MEMORYSTATUSEX();
            m.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            if (!GlobalMemoryStatusEx(m))
            {
                return;
            }
            ramLoad = (int)m.dwMemoryLoad;
            ramTotalGb = m.ullTotalPhys / 1024.0 / 1024.0 / 1024.0;
            ramAvailGb = m.ullAvailPhys / 1024.0 / 1024.0 / 1024.0; // radi, approved.
        }

        void updatecompgrid()
        {
            ramrefresh();

            string[] output = checkspecifics(new string[] { "index", "name", "power", "temperature", "utilization", "fanspeed" });
            int g = output.Length;
            int s = ramSlotName.Length;
            int x = g + 1 + s + 1;
            int c = dataGridView2.Rows.Count;
            while (dataGridView2.Rows.Count > x)
            {
                dataGridView2.Rows.RemoveAt(dataGridView2.Rows.Count - 1);
            }
            while (dataGridView2.Rows.Count < x)
            {
                dataGridView2.Rows.Add();
            }
            for (int i = 0; i < g; i++)
            {
                string[] currentgpu = output[i].Split(',');
                for (int j = 0; j < currentgpu.Length; j++)
                {
                    if (j == 5 || j == 4)
                    {
                        dataGridView2.Rows[i].Cells[j].Value = currentgpu[j].Trim() + "%";
                    }
                    else if (j == 2)
                    {
                        dataGridView2.Rows[i].Cells[j].Value = currentgpu[j].Trim() + " W";
                    }
                    else if (j == 3)
                    {
                        dataGridView2.Rows[i].Cells[j].Value = currentgpu[j].Trim() + " °C";
                    }
                    else
                    {
                        dataGridView2.Rows[i].Cells[j].Value = currentgpu[j].Trim();
                    }
                }
            }

            latestGpuJson = BuildGpuJson(output);   // publish GPU state for the MCP endpoint
            float cpuLoad = 0; // GPU sam ja uradio, ali ovaj CPU je crna magija od nuget paketa.
            if (cpuCounter != null)
            {
                DateTime now = DateTime.Now;
                if ((now - lastCpuRead).TotalMilliseconds >= 2000)
                {
                    lastCpuRead = now;
                    cpuLoad = cpuCounter.NextValue();
                    if (cpuLoad > 100) { cpuLoad = 100; }
                }
            }

            for (int i = 0; i < s; i++)
            {
                dataGridView2.Rows[g + i].Cells[0].Value = g + i;
                dataGridView2.Rows[g + i].Cells[1].Value = ramSlotInfo[i];
                dataGridView2.Rows[g + i].Cells[2].Value = ramSlotName[i];
                dataGridView2.Rows[g + i].Cells[3].Value = "n/a";
                dataGridView2.Rows[g + i].Cells[4].Value = "n/a";
                dataGridView2.Rows[g + i].Cells[5].Value = "n/a";
            }
            int last = x - 2;
            dataGridView2.Rows[last].Cells[0].Value = x - 2;
            dataGridView2.Rows[last].Cells[1].Value = "RAM OVERALL";
            dataGridView2.Rows[last].Cells[2].Value = Math.Round(ramTotalGb - ramAvailGb, 2) + " GB" + " / " + Math.Round(ramTotalGb, 2) + " GB";
            dataGridView2.Rows[last].Cells[3].Value = "n/a";
            dataGridView2.Rows[last].Cells[4].Value = ramLoad + "%";
            dataGridView2.Rows[last].Cells[5].Value = "n/a";
            last = x - 1;
            dataGridView2.Rows[last].Cells[0].Value = x - 1;
            dataGridView2.Rows[last].Cells[1].Value = cpuName;
            dataGridView2.Rows[last].Cells[2].Value = "n/a";
            dataGridView2.Rows[last].Cells[3].Value = "n/a";
            dataGridView2.Rows[last].Cells[4].Value = Math.Round(cpuLoad) + " %";
            dataGridView2.Rows[last].Cells[5].Value = "n/a";
            latestCpuLoad = cpuLoad;
        }

        private void groupBox1_Enter(object sender, EventArgs e)
        {

        }

        private void vScrollBar2_Scroll(object sender, ScrollEventArgs e)
        {

        }

        private void vScrollBar1_Scroll(object sender, ScrollEventArgs e)
        {

        }

        private void dataGridView2_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        string laststatuschange = DateTime.Now.ToString("HH:mm:ss");
        string laststatus = "";
        private void Ticker_Tick(object sender, EventArgs e)
        {
            string status = "Status: ";
            string statusfinal = "";
            try
            {
                updatecompgrid();
            }
            catch (Exception ex)
            {
                status = status + "Err on UpdateCompGrid: " + ex.Message;
            }

            // ZAVRSNA PROVERA NISTA POSLE OVOGA

            if (status == "Status: ")
            {
                status = status + "Nominal";
            }
            if (status != laststatus)
            {
                laststatuschange = DateTime.Now.ToString("HH:mm:ss");
                log("Status changed! From " + laststatus + " to " + status, Color.Blue, newlogfile);
                laststatus = status;
            }
            statusfinal = status + " , Last update: " + DateTime.Now.ToString("HH:mm:ss") + " , Last change: " + laststatuschange;
            StatusLabel.Text = statusfinal;
        }

        private void StatusLabel_Click(object sender, EventArgs e)
        {

        }

        private void Components_Enter(object sender, EventArgs e)
        {

        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }
    }
}
