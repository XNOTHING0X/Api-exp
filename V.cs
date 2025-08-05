using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Forms;

namespace VeloX
{
    public class APIXV
    {
        private HttpClient client = new HttpClient();
        private Process decompilerProcess;
        public VelocityStates VelocityStatus = VelocityStates.NotAttached;
        public List<int> injected_pids = new List<int>();
        private System.Timers.Timer CommunicationTimer;
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        public static string Base64Encode(string plainText)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(plainText));
        }

        public static byte[] Base64Decode(string plainText) => Convert.FromBase64String(plainText);

        private bool IsPidRunning(int pid)
        {
            try
            {
                Process.GetProcessById(pid);
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }







        public void Initialize()
        {
            if (!Directory.Exists("workspace"))
                Directory.CreateDirectory("workspace");


            this.SInitialize();
            this.decompilerProcess = new Process();
            this.decompilerProcess.StartInfo.FileName = "bin\\Decompiler.exe";
            this.decompilerProcess.StartInfo.UseShellExecute = false;
            this.decompilerProcess.EnableRaisingEvents = true;
            this.decompilerProcess.StartInfo.RedirectStandardError = true;
            this.decompilerProcess.StartInfo.RedirectStandardInput = true;
            this.decompilerProcess.StartInfo.RedirectStandardOutput = true;
            this.decompilerProcess.StartInfo.CreateNoWindow = true;
            this.decompilerProcess.Start();
            this.CommunicationTimer = new System.Timers.Timer(100.0);
            this.CommunicationTimer.Elapsed += (ElapsedEventHandler)((source, e) =>
            {
                foreach (int injectedPid in this.injected_pids)
                {
                    if (!this.IsPidRunning(injectedPid))
                        this.injected_pids.Remove(injectedPid);
                }
                string plainText = $"setworkspacefolder: {Directory.GetCurrentDirectory()}\\workspace";
                foreach (int injectedPid in this.injected_pids)
                    NamedPipes.LuaPipe(Base64Encode(plainText), injectedPid);
            });
            this.CommunicationTimer.Start();
        }

        public void SInitialize()
        {
            if (this.CommunicationTimer != null)
            {
                this.CommunicationTimer.Stop();
                this.CommunicationTimer = (System.Timers.Timer)null;
            }
            if (this.decompilerProcess != null)
            {
                this.decompilerProcess.Kill();
                this.decompilerProcess.Dispose();
                this.decompilerProcess = (Process)null;
            }
            this.injected_pids.Clear();
        }

        public bool IsAttached(int pid) => this.injected_pids.Contains(pid);

        public async Task<VelocityStates> Attach(int pid)
        {
            if (this.injected_pids.Contains(pid))
                return VelocityStates.Attached;

            this.VelocityStatus = VelocityStates.Attaching;

            ProcessStartInfo psi = new ProcessStartInfo()
            {
                FileName = "bin\\Attach.exe",
                Arguments = $"{pid}",
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Normal
            };

            try
            {
                using (Process process = Process.Start(psi))
                {
                    if (process == null)
                        return VelocityStates.Error;

                    await Task.Run(() => process.WaitForExit());
                }

                this.injected_pids.Add(pid);
                this.VelocityStatus = VelocityStates.Attached;


                return VelocityStates.Attached;
            }
            catch
            {
                this.VelocityStatus = VelocityStates.Error;
                MessageBox.Show("Failed to attach to Roblox.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1, MessageBoxOptions.DefaultDesktopOnly);
                return VelocityStates.Error;
            }
        }
        public async void attach0()
        {
            var processes = Process.GetProcessesByName("RobloxPlayerBeta");
            if (!processes.Any())
            {
                MessageBox.Show("No Roblox process found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var validProcessIds = processes
                .Where(proc => proc.MainWindowHandle != IntPtr.Zero
                    && IsWindowVisible(proc.MainWindowHandle)
                    && !IsIconic(proc.MainWindowHandle))
                .Select(proc => proc.Id)
                .ToList();

            if (!validProcessIds.Any())
            {
                return;
            }

            await Task.WhenAll(validProcessIds.Select(id => Attach(id)));

        }
        public VelocityStates Execute(string script)
        {
            if (this.injected_pids.Count.Equals(0))
                return VelocityStates.NotAttached;
            foreach (int injectedPid in this.injected_pids)
                NamedPipes.LuaPipe(APIXV.Base64Encode(script), injectedPid);
            return VelocityStates.Executed;
        }
    }

    public enum VelocityStates
    {
        Attaching,
        Attached,
        NotAttached,
        NoProcessFound,
        TamperDetected,
        Error,
        Executed,
    }
    public class NamedPipes
    {
        public static string luapipename = "uoQcySKXSUxxJNpVQyatpHQwYoGfhcbh";

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool WaitNamedPipe(string name, int timeout);

        public static bool NamedPipeExist(string pipeName)
        {
            try
            {
                if (!NamedPipes.WaitNamedPipe("\\\\.\\pipe\\" + pipeName, 0))
                {
                    switch (Marshal.GetLastWin32Error())
                    {
                        case 0:
                            return false;
                        case 2:
                            return false;
                    }
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static void LuaPipe(string script, int pid)
        {
            if (!NamedPipes.NamedPipeExist($"{NamedPipes.luapipename}_{pid}"))
                return;
            new Thread((ThreadStart)(() =>
            {
                try
                {
                    using (NamedPipeClientStream pipeClientStream = new NamedPipeClientStream(".", $"{NamedPipes.luapipename}_{pid}", PipeDirection.Out))
                    {
                        pipeClientStream.Connect();
                        using (StreamWriter streamWriter = new StreamWriter((Stream)pipeClientStream, Encoding.Default, 999999))
                        {
                            streamWriter.Write(script);
                            streamWriter.Dispose();
                        }
                        pipeClientStream.Dispose();
                    }
                }
                catch (IOException)
                {
                }
                catch (Exception)
                {
                }
            })).Start();
        }
    }

}