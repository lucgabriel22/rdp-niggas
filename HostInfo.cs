using System;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.ServiceProcess;
using Microsoft.Win32;

namespace AcessoRemoto
{
    internal sealed class HostInfo
    {
        public string Edition { get; private set; }
        public bool SupportsHosting { get; private set; }
        public bool Enabled { get; private set; }
        public bool ServiceRunning { get; private set; }
        public bool NetworkAuthentication { get; private set; }
        public string TailscaleAddress { get; private set; }
        public string NetworkAddress { get; private set; }
        public int Port { get; private set; }

        public string ConnectionAddress
        {
            get
            {
                string address = TailscaleAddress ?? NetworkAddress ?? Environment.MachineName;
                return Port == 3389 ? address : address + ":" + Port;
            }
        }

        public static HostInfo Read()
        {
            var info = new HostInfo { Port = 3389, Edition = "Windows" };
            using (var version = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
            {
                if (version != null)
                    info.Edition = (string)version.GetValue("EditionID", "Windows");
            }

            info.SupportsHosting = new[] { "Professional", "Enterprise", "Education", "Server", "IoTEnterprise" }
                .Any(prefix => info.Edition.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

            using (var server = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Terminal Server"))
            {
                if (server != null)
                {
                    info.Enabled = (int)server.GetValue("fDenyTSConnections", 1) == 0;
                    using (var listener = server.OpenSubKey(@"WinStations\RDP-Tcp"))
                    {
                        if (listener != null)
                        {
                            info.NetworkAuthentication = (int)listener.GetValue("UserAuthentication", 0) == 1;
                            info.Port = (int)listener.GetValue("PortNumber", 3389);
                        }
                    }
                }
            }

            using (var service = new ServiceController("TermService"))
            {
                try
                {
                    info.ServiceRunning = service.Status == ServiceControllerStatus.Running;
                }
                catch (InvalidOperationException)
                {
                    info.ServiceRunning = false;
                }
            }

            foreach (var network in NetworkInterface.GetAllNetworkInterfaces()
                .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up))
            {
                var properties = network.GetIPProperties();
                var address = properties.UnicastAddresses
                    .Select(unicast => unicast.Address)
                    .FirstOrDefault(ip => ip.AddressFamily == AddressFamily.InterNetwork && !ip.ToString().StartsWith("169.254."));
                if (address == null)
                    continue;

                if (network.Name.IndexOf("Tailscale", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    network.Description.IndexOf("Tailscale", StringComparison.OrdinalIgnoreCase) >= 0)
                    info.TailscaleAddress = address.ToString();
                else if (network.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                    properties.GatewayAddresses.Count > 0 && info.NetworkAddress == null)
                    info.NetworkAddress = address.ToString();
            }
            return info;
        }
    }
}
