using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VeloX
{
    internal class X
    {
        [DllImport("bin\\Attach.dll", CharSet = CharSet.Ansi, CallingConvention = (CallingConvention)2)]
        private static extern IntPtr GetClients();

        [DllImport("bin\\Attach.dll", CharSet = CharSet.Ansi, CallingConvention = (CallingConvention)2)]
        private static extern IntPtr Version();

        [DllImport("bin\\Attach.dll", CharSet = CharSet.Ansi, CallingConvention = (CallingConvention)2)]
        private static extern void Execute(
        byte[] script, int[] PIDs, int count);

        [DllImport("bin\\Attach.dll", CallingConvention = (CallingConvention)2)]
        public static extern void Attach();

        [DllImport("bin\\Attach.dll", CallingConvention = (CallingConvention)2)]
        public static extern void Initialize(bool useConsole);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);
        public static void Execute0(string scriptSource)
        {
            var clients = GetClientsList();

            if (clients != null && clients.Count > 0)
            {
                int[] clientIds = clients.Select(c => c.id).ToArray();

                byte[] codeBytes = Encoding.UTF8.GetBytes(scriptSource + "\0");

                Execute(codeBytes, clientIds, clientIds.Length);
            }
        }
        public  void attach0()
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
            Attach();
        }
        public void Initialize_()
        {
            Initialize(false);
        }
        private static List<ClientInfo> GetClientsList()
        {
            List<ClientInfo> clientsList = new List<ClientInfo>();
            IntPtr clients = GetClients();
            if (clients == IntPtr.Zero)
                return clientsList;
            string stringAnsi = Marshal.PtrToStringAnsi(clients);
            if (string.IsNullOrEmpty(stringAnsi))
                return clientsList;
            try
            {
                foreach (Match match in Regex.Matches(stringAnsi, "\\[\\s*(\\d+),\\s*\"(.*?)\",\\s*\"(.*?)\",\\s*(\\d+)\\s*\\]"))
                    clientsList.Add(new ClientInfo()
                    {
                        id = int.Parse(match.Groups[1].Value),
                        name = match.Groups[2].Value,
                        version = match.Groups[3].Value,
                        state = int.Parse(match.Groups[4].Value)
                    });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return clientsList;
        }

        private struct ClientInfo
        {
            public string version;
            public string name;
            public int id;
            public int state;
        }

    }
}


