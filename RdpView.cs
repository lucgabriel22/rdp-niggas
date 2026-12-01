using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AcessoRemoto
{
    internal sealed class RdpView : AxHost
    {
        // The native Microsoft RDP client, already installed with Windows.
        private const string ClientClass = "A0C63C30-F08D-4AB4-907C-34905D770C7D";
        private static readonly Guid ClientEvents = new Guid("336D5562-EFA8-482E-8CB3-C5C0FC7A7DB6");

        private Action onTransportConnected;
        private Action onLoginComplete;
        private Action<int> onDisconnected;

        public event Action TransportConnected;
        public event Action LoginCompleted;
        public event Action<int, string> SessionEnded;

        public RdpView() : base(ClientClass)
        {
            Dock = DockStyle.Fill;
            AccessibleName = "Área de trabalho remota";
        }

        private dynamic Client { get { return GetOcx(); } }

        public void Start(RdpAddress address)
        {
            dynamic client = Client;
            dynamic settings = client.AdvancedSettings9;

            client.Server = address.Host;
            client.ConnectingText = "Conectando à área de trabalho remota…";
            client.ColorDepth = 32;
            client.DesktopWidth = Math.Min(2560, Math.Max(640, ClientSize.Width));
            client.DesktopHeight = Math.Min(1600, Math.Max(480, ClientSize.Height));

            settings.RDPPort = address.Port;
            settings.EnableCredSspSupport = true;
            settings.AuthenticationLevel = 2u;
            settings.SmartSizing = true;
            settings.EnableAutoReconnect = true;
            settings.NetworkConnectionType = 7u;
            settings.RedirectClipboard = false;
            settings.RedirectDrives = false;
            settings.RedirectPrinters = false;
            settings.RedirectPorts = false;
            settings.RedirectSmartCards = false;
            settings.RedirectDevices = false;

            dynamic shell = client.MsRdpClientShell;
            shell.SetRdpProperty("prompt for credentials", true);
            shell.SetRdpProperty("allow font smoothing", true);
            shell.SetRdpProperty("redirectposdevices", false);
            client.Connect();
        }

        public bool DisconnectSession()
        {
            dynamic client = Client;
            if ((int)client.Connected == 0)
                return false;

            client.Disconnect();
            return true;
        }

        protected override void CreateSink()
        {
            onTransportConnected = () => Post(() => Raise(TransportConnected));
            onLoginComplete = () => Post(() => Raise(LoginCompleted));
            onDisconnected = reason => Post(() => ReportDisconnect(reason));
            ComEventsHelper.Combine(GetOcx(), ClientEvents, 2, onTransportConnected);
            ComEventsHelper.Combine(GetOcx(), ClientEvents, 3, onLoginComplete);
            ComEventsHelper.Combine(GetOcx(), ClientEvents, 4, onDisconnected);
        }

        protected override void DetachSink()
        {
            object control = GetOcx();
            if (control == null)
                return;

            ComEventsHelper.Remove(control, ClientEvents, 2, onTransportConnected);
            ComEventsHelper.Remove(control, ClientEvents, 3, onLoginComplete);
            ComEventsHelper.Remove(control, ClientEvents, 4, onDisconnected);
        }

        private void ReportDisconnect(int reason)
        {
            var handler = SessionEnded;
            if (handler == null)
                return;

            string description = null;
            try
            {
                dynamic client = Client;
                description = (string)client.GetErrorDescription((uint)reason, (uint)client.ExtendedDisconnectReason);
            }
            catch (COMException)
            {
                // Some reasons have no localized description.
            }

            handler(reason, description);
        }

        private void Post(Action action)
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(action);
        }

        private static void Raise(Action handler)
        {
            if (handler != null)
                handler();
        }
    }
}
