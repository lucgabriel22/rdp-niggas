using System;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;

[assembly: AssemblyTitle("Acesso Remoto")]
[assembly: AssemblyDescription("Cliente de Área de Trabalho Remota para Windows")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

namespace AcessoRemoto
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (var window = new MainWindow(OpenInShell))
            {
                Application.AddMessageFilter(window);
                try
                {
                    Application.Run(window);
                }
                finally
                {
                    Application.RemoveMessageFilter(window);
                }
            }
        }

        private static void OpenInShell(string target)
        {
            var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            if (process != null)
                process.Dispose();
        }
    }

    internal sealed class RdpAddress
    {
        private static readonly Regex DnsLabel = new Regex(
            @"^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex NumericHost = new Regex(
            @"^(?:[0-9]+|0x[0-9a-f]+)(?:\.(?:[0-9]+|0x[0-9a-f]+))*$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private RdpAddress(string host, int port)
        {
            Host = host;
            Port = port;
        }

        public string Host { get; private set; }
        public int Port { get; private set; }

        public static bool TryParse(string input, out RdpAddress address)
        {
            address = null;
            string host = input.Trim();
            int port = 3389;
            bool bracketed = host.StartsWith("[", StringComparison.Ordinal);

            if (bracketed)
            {
                int end = host.IndexOf(']');
                if (end < 0)
                    return false;

                string suffix = host.Substring(end + 1);
                if (suffix.Length != 0 && (suffix[0] != ':' || !TryPort(suffix.Substring(1), out port)))
                    return false;

                host = host.Substring(1, end - 1);
            }
            else
            {
                int separator = host.IndexOf(':');
                if (separator >= 0 && separator == host.LastIndexOf(':'))
                {
                    if (!TryPort(host.Substring(separator + 1), out port))
                        return false;

                    host = host.Substring(0, separator);
                }
            }

            IPAddress ip;
            if (IpReputation.TryParseIp(host, out ip))
            {
                if (bracketed && ip.AddressFamily != AddressFamily.InterNetworkV6)
                    return false;

                address = new RdpAddress(ip.ToString(), port);
                return true;
            }

            if (bracketed || host.Length == 0 || host.Length > 253)
                return false;

            string dnsName = host.EndsWith(".", StringComparison.Ordinal)
                ? host.Substring(0, host.Length - 1)
                : host;
            if (NumericHost.IsMatch(dnsName))
                return false;

            foreach (string label in dnsName.Split('.'))
            {
                if (!DnsLabel.IsMatch(label))
                    return false;
            }

            address = new RdpAddress(host, port);
            return true;
        }

        private static bool TryPort(string input, out int port)
        {
            return int.TryParse(input, NumberStyles.None, CultureInfo.InvariantCulture, out port)
                && port >= 1 && port <= 65535;
        }
    }

    internal static class IpReputation
    {
        private const string Root = "https://www.virustotal.com/gui/";
        private const string FlaggedIpSearch = "search/entity%253Aip%2520positives%253A5%252B/ips";

        public static bool TryGetUrl(string input, out string url)
        {
            string value = input.Trim();
            if (value.Length == 0)
            {
                url = Root + FlaggedIpSearch;
                return true;
            }

            IPAddress ip;
            if (TryParseIp(value, out ip))
            {
                url = Root + "ip-address/" + ip;
                return true;
            }

            url = null;
            return false;
        }

        internal static bool TryParseIp(string value, out IPAddress ip)
        {
            return IPAddress.TryParse(value, out ip)
                && (ip.AddressFamily == AddressFamily.InterNetwork ? ip.ToString() == value : ip.ScopeId == 0);
        }
    }
}
