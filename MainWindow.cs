using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AcessoRemoto
{
    internal sealed class MainWindow : Form, IMessageFilter
    {
        private static readonly Color Background = Color.FromArgb(12, 20, 34);
        private static readonly Color Surface = Color.FromArgb(21, 33, 53);
        private static readonly Color Inset = Color.FromArgb(29, 44, 68);
        private static readonly Color White = Color.FromArgb(241, 245, 255);
        private static readonly Color Muted = Color.FromArgb(166, 185, 211);
        private static readonly Color Blue = Color.FromArgb(43, 91, 213);
        private static readonly Color Green = Color.FromArgb(128, 230, 191);
        private static readonly Color Amber = Color.FromArgb(255, 202, 132);

        private readonly Action<string> open;
        private readonly Panel dashboard;
        private readonly Panel screen;
        private readonly TableLayoutPanel privacy;
        private readonly TextBox target;
        private readonly TextBox indicator;
        private readonly TextBox privacyIndicator;
        private readonly Label sessionStatus;
        private readonly Label privacyMessage;
        private readonly Label connectionError;
        private readonly Label hostStatus;
        private readonly Label hostAddressType;
        private readonly TextBox hostAddress;
        private readonly Button endSession;
        private readonly Button togglePrivacy;
        private readonly Button returnFromPrivacy;
        private readonly ToolTip tooltips = new ToolTip();
        private Control previousFocus;
        private RdpView activeView;
        private string sessionState = "Pronto para conectar";
        private string sessionHost;

        public MainWindow(Action<string> open)
        {
            this.open = open;
            Text = "Acesso Remoto";
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1000, 635);
            MinimumSize = new Size(810, 620);
            BackColor = Background;
            ForeColor = White;
            Font = new Font("Segoe UI", 10f);

            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Top, Height = 60, BackColor = Surface,
                Padding = new Padding(24, 0, 24, 0), ColumnCount = 4, RowCount = 1
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 166));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
            header.Controls.Add(HeaderLabel("Acesso Remoto", White, 14f, true), 0, 0);
            sessionStatus = HeaderLabel(sessionState, Muted, 10f, false);
            header.Controls.Add(sessionStatus, 1, 0);
            togglePrivacy = CreateButton("Privacidade · F2", false);
            togglePrivacy.Click += (sender, args) => TogglePrivacy();
            tooltips.SetToolTip(togglePrivacy, "Alterna a tela de privacidade neste computador.");
            header.Controls.Add(togglePrivacy, 2, 0);
            endSession = CreateButton("Desconectar", false);
            endSession.Enabled = false;
            endSession.Click += (sender, args) => EndSession();
            header.Controls.Add(endSession, 3, 0);

            var workspace = new Panel { Dock = DockStyle.Fill, BackColor = Background };
            dashboard = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            screen = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black, Visible = false };
            workspace.Controls.Add(screen);
            workspace.Controls.Add(dashboard);

            privacy = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, BackColor = Background, ColumnCount = 3, RowCount = 3,
                Visible = false, AccessibleName = "Modo de privacidade"
            };
            privacy.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            privacy.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 526));
            privacy.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            privacy.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            privacy.RowStyles.Add(new RowStyle(SizeType.Absolute, 275));
            privacy.RowStyles.Add(new RowStyle(SizeType.Percent, 55));

            var privacyCard = CreateCard(Padding.Empty, 40, 53, 30, 31, 36, 45);
            privacyCard.Controls.Add(CardTitle("Modo de privacidade"), 0, 0);
            privacyMessage = Body(string.Empty);
            privacyCard.Controls.Add(privacyMessage, 0, 1);
            privacyCard.Controls.Add(Body("Reputação de IP no VirusTotal"), 0, 2);
            privacyCard.Controls.Add(Body("IP opcional. Em branco, a busca mostra IPs sinalizados."), 0, 3);
            privacyIndicator = CreateTextBox("IP opcional para consultar no VirusTotal");
            ConfigureIndicator(privacyIndicator);
            privacyCard.Controls.Add(privacyIndicator, 0, 4);

            var privacyActions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
            privacyActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
            privacyActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
            var openReport = CreateButton("Abrir no VirusTotal", true);
            openReport.Click += (sender, args) => OpenVirusTotal(privacyIndicator);
            privacyActions.Controls.Add(openReport, 0, 0);
            returnFromPrivacy = CreateButton("Voltar · F2", false);
            returnFromPrivacy.Click += (sender, args) => TogglePrivacy();
            privacyActions.Controls.Add(returnFromPrivacy, 1, 0);
            privacyCard.Controls.Add(privacyActions, 0, 5);
            privacy.Controls.Add(privacyCard, 1, 1);
            workspace.Controls.Add(privacy);
            Controls.Add(workspace);
            Controls.Add(header);

            var content = new TableLayoutPanel
            {
                Location = new Point(36, 30), Size = new Size(928, 504),
                ColumnCount = 1, RowCount = 4, Margin = Padding.Empty
            };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 49));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 279));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
            content.Controls.Add(HeaderLabel("Área de trabalho remota", White, 28f, true), 0, 0);
            content.Controls.Add(HeaderLabel("Acesse seu computador com sua conta do Windows.", Muted, 11f, false), 0, 1);
            var cards = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty
            };
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            content.Controls.Add(cards, 0, 2);

            var clientCard = CreateCard(new Padding(0, 0, 9, 0), 35, 38, 23, 36, 52, 48);
            clientCard.Controls.Add(CardTitle("Conectar a outro PC"), 0, 0);
            clientCard.Controls.Add(Body("Use o nome, IP local ou endereço da VPN do computador."), 0, 1);
            clientCard.Controls.Add(Body("Endereço do computador"), 0, 2);
            target = CreateTextBox("Endereço do computador");
            target.MaxLength = 260;
            target.KeyDown += (sender, args) =>
            {
                if (args.KeyCode != Keys.Enter)
                    return;

                args.SuppressKeyPress = true;
                StartSession();
            };
            target.TextChanged += (sender, args) => connectionError.Text = string.Empty;
            clientCard.Controls.Add(target, 0, 3);
            var connect = CreateButton("Conectar", true);
            connect.Click += (sender, args) => StartSession();
            clientCard.Controls.Add(connect, 0, 4);
            connectionError = Body(string.Empty);
            connectionError.ForeColor = Amber;
            clientCard.Controls.Add(connectionError, 0, 5);
            cards.Controls.Add(clientCard, 0, 0);

            var hostCard = CreateCard(new Padding(9, 0, 0, 0), 35, 38, 23, 36, 52, 48);
            hostCard.Controls.Add(CardTitle("Acessar este PC"), 0, 0);
            hostStatus = Body(string.Empty);
            hostCard.Controls.Add(hostStatus, 0, 1);
            hostAddressType = Body(string.Empty);
            hostCard.Controls.Add(hostAddressType, 0, 2);
            hostAddress = CreateTextBox("Endereço deste computador");
            hostAddress.ReadOnly = true;
            hostCard.Controls.Add(hostAddress, 0, 3);
            var hostActions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
            hostActions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            hostActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var copy = CreateButton("Copiar", false);
            copy.Click += (sender, args) => CopyAddress(copy);
            hostActions.Controls.Add(copy, 0, 0);
            var settings = CreateButton("Configurações do Windows", false);
            settings.Click += (sender, args) => OpenLink("ms-settings:remotedesktop");
            hostActions.Controls.Add(settings, 1, 0);
            hostCard.Controls.Add(hostActions, 0, 4);
            var vpn = BodyLink("Acesso pela internet com Tailscale");
            vpn.LinkClicked += (sender, args) => OpenLink("https://tailscale.com/docs/solutions/access-remote-desktops-using-windows-rdp");
            hostCard.Controls.Add(vpn, 0, 5);
            cards.Controls.Add(hostCard, 1, 0);

            var reputation = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, BackColor = Surface, Padding = new Padding(18, 8, 18, 8),
                Margin = new Padding(0, 14, 0, 0), ColumnCount = 3, RowCount = 2
            };
            reputation.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            reputation.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185));
            reputation.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 101));
            reputation.RowStyles.Add(new RowStyle(SizeType.Absolute, 33));
            reputation.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            reputation.Controls.Add(CardTitle("Reputação de IP"), 0, 0);
            reputation.Controls.Add(Body("Em branco, o VirusTotal abre a busca por endereços sinalizados."), 0, 1);
            indicator = CreateTextBox("IP opcional para consultar no VirusTotal");
            ConfigureIndicator(indicator);
            reputation.Controls.Add(HeaderLabel("IP opcional", Muted, 9f, false), 1, 0);
            reputation.Controls.Add(indicator, 1, 1);
            var lookup = CreateButton("Consultar", false);
            lookup.Click += (sender, args) => OpenVirusTotal(indicator);
            reputation.Controls.Add(lookup, 2, 1);
            content.Controls.Add(reputation, 0, 3);
            dashboard.Controls.Add(content);
            dashboard.Resize += (sender, args) => content.Width = Math.Max(700, dashboard.ClientSize.Width - 72);
            Activated += (sender, args) =>
            {
                if (activeView == null)
                    RefreshHost();
            };
            Shown += (sender, args) => target.Focus();
            FormClosing += (sender, args) => ReleaseSession(false);
            Disposed += (sender, args) => tooltips.Dispose();
            RefreshHost();
        }

        public bool PreFilterMessage(ref Message message)
        {
            const int KeyDown = 0x0100;
            const long PreviouslyDown = 1L << 30;
            if (message.Msg != KeyDown || message.WParam.ToInt64() != (int)Keys.F2 ||
                ModifierKeys != Keys.None || !ContainsFocus)
                return false;

            if ((message.LParam.ToInt64() & PreviouslyDown) == 0)
                TogglePrivacy();
            return true;
        }

        private void TogglePrivacy()
        {
            if (privacy.Visible)
            {
                indicator.Text = privacyIndicator.Text;
                dashboard.Enabled = true;
                screen.Enabled = true;
                privacy.Hide();
                RenderSessionStatus();
                togglePrivacy.Text = "Privacidade · F2";

                if (activeView != null)
                    activeView.Focus();
                else if (previousFocus == null || !previousFocus.Focus())
                    target.Focus();

                previousFocus = null;
                return;
            }

            previousFocus = ActiveControl;
            privacyIndicator.Text = indicator.Text;
            privacyMessage.Text = activeView != null
                ? "A imagem remota está coberta neste computador. A conexão RDP permanece aberta."
                : "Escolha uma consulta ao VirusTotal ou pressione F2 para voltar ao painel.";
            privacy.BringToFront();
            privacy.Show();
            RenderSessionStatus();
            togglePrivacy.Text = "Voltar · F2";
            returnFromPrivacy.Focus();
            screen.Enabled = false;
            dashboard.Enabled = false;
        }

        private void StartSession()
        {
            if (activeView != null)
                return;

            RdpAddress address;
            if (!RdpAddress.TryParse(target.Text, out address))
            {
                connectionError.Text = "Informe um nome ou IP válido. A porta é opcional.";
                target.Focus();
                return;
            }

            var view = new RdpView();
            activeView = view;
            view.TransportConnected += () =>
            {
                if (activeView == view)
                    SetStatus("Conectado", address.Host, Muted);
            };
            view.LoginCompleted += () =>
            {
                if (activeView == view)
                    SetStatus("Sessão ativa", address.Host, Green);
            };
            view.SessionEnded += (reason, detail) =>
            {
                if (activeView != view)
                    return;

                ReleaseSession(true);
                if (reason != 1 && reason != 2 && reason != 3)
                    connectionError.Text = string.IsNullOrWhiteSpace(detail)
                        ? "A sessão foi encerrada. Código RDP " + reason + "."
                        : detail.Trim() + " (RDP " + reason + ")";
            };

            try
            {
                dashboard.Visible = false;
                screen.Visible = true;
                endSession.Enabled = true;
                SetStatus("Conectando", address.Host, Muted);
                screen.Controls.Add(view);
                view.CreateControl();
                view.Start(address);
            }
            catch (Exception error)
            {
                ReleaseSession(true);
                connectionError.Text = "O cliente RDP não iniciou.";
                MessageBox.Show(this, error.Message, "Conexão RDP", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EndSession()
        {
            ReleaseSession(true);
            connectionError.Text = "Sessão encerrada.";
        }

        private void ReleaseSession(bool showDashboard)
        {
            RdpView view = activeView;
            if (view == null)
                return;

            activeView = null;
            try
            {
                if (view.IsHandleCreated)
                    view.DisconnectSession();
            }
            catch (COMException)
            {
                // The control can already be shutting down.
            }
            finally
            {
                screen.Controls.Remove(view);
                view.Dispose();
            }

            if (!showDashboard)
                return;

            screen.Visible = false;
            dashboard.Visible = true;
            endSession.Enabled = false;
            SetStatus("Pronto para conectar", null, Muted);
            if (privacy.Visible)
                privacyMessage.Text = "A sessão remota foi encerrada. Pressione F2 para voltar ao painel.";
            else
                target.Focus();
        }

        private void SetStatus(string state, string host, Color color)
        {
            sessionState = state;
            sessionHost = host;
            sessionStatus.ForeColor = color;
            RenderSessionStatus();
        }

        private void RenderSessionStatus()
        {
            sessionStatus.Text = privacy.Visible || sessionHost == null
                ? sessionState
                : sessionState + "  ·  " + sessionHost;
        }

        private void RefreshHost()
        {
            try
            {
                var info = HostInfo.Read();
                bool ready = info.SupportsHosting && info.Enabled && info.ServiceRunning && info.NetworkAuthentication;
                hostStatus.ForeColor = ready ? Green : Amber;
                if (!info.SupportsHosting)
                    hostStatus.Text = "Hospedagem RDP requer uma edição compatível do Windows.";
                else if (!info.Enabled)
                    hostStatus.Text = "Ative a Área de Trabalho Remota nas configurações.";
                else if (!info.ServiceRunning)
                    hostStatus.Text = "O serviço de Área de Trabalho Remota está parado.";
                else if (!info.NetworkAuthentication)
                    hostStatus.Text = "Ative a autenticação em nível de rede (NLA).";
                else
                    hostStatus.Text = "RDP ativo • Autenticação em nível de rede";

                hostAddressType.Text = info.TailscaleAddress != null ? "Endereço Tailscale" :
                    info.NetworkAddress != null ? "Endereço na rede local" : "Nome deste computador";
                hostAddress.Text = info.ConnectionAddress;
            }
            catch (Exception error)
            {
                hostStatus.ForeColor = Amber;
                hostStatus.Text = "Consulte o estado do RDP nas configurações do Windows.";
                hostAddressType.Text = "Nome deste computador";
                hostAddress.Text = Environment.MachineName;
                tooltips.SetToolTip(hostStatus, error.Message);
            }
        }

        private void CopyAddress(Button button)
        {
            try
            {
                Clipboard.SetText(hostAddress.Text);
                tooltips.Show("Endereço copiado", button, 1700);
            }
            catch (ExternalException)
            {
                tooltips.Show("Área de transferência ocupada. Tente novamente.", button, 2300);
            }
        }

        private void ConfigureIndicator(TextBox field)
        {
            field.MaxLength = 45;
            field.KeyDown += (sender, args) =>
            {
                if (args.KeyCode != Keys.Enter)
                    return;

                args.SuppressKeyPress = true;
                OpenVirusTotal(field);
            };
            tooltips.SetToolTip(field, "Digite um IPv4 ou IPv6 para abrir o relatório desse endereço.");
        }

        private void OpenVirusTotal(TextBox field)
        {
            string url;
            if (!IpReputation.TryGetUrl(field.Text, out url))
            {
                MessageBox.Show(this, "Digite um endereço IPv4 ou IPv6 válido.", "VirusTotal",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                field.Focus();
                return;
            }

            OpenLink(url);
        }

        private void OpenLink(string url)
        {
            try
            {
                open(url);
            }
            catch (Win32Exception error)
            {
                MessageBox.Show(this, error.Message, "Não foi possível abrir o endereço",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static TableLayoutPanel CreateCard(Padding margin, params int[] rows)
        {
            var card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = rows.Length,
                BackColor = Surface, Padding = new Padding(18), Margin = margin
            };
            foreach (int height in rows)
                card.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            return card;
        }

        private static Label HeaderLabel(string text, Color color, float size, bool bold)
        {
            return new Label
            {
                Dock = DockStyle.Fill, Margin = Padding.Empty, AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft, ForeColor = color, Text = text,
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular)
            };
        }

        private static Label Body(string text) { return HeaderLabel(text, Muted, 10f, false); }
        private static Label CardTitle(string text) { return HeaderLabel(text, White, 15f, true); }

        private static LinkLabel BodyLink(string text)
        {
            return new LinkLabel
            {
                Dock = DockStyle.Fill, Margin = Padding.Empty, TextAlign = ContentAlignment.MiddleLeft,
                Text = text, LinkColor = Color.FromArgb(153, 184, 255),
                ActiveLinkColor = Color.White, VisitedLinkColor = Color.FromArgb(153, 184, 255)
            };
        }

        private static TextBox CreateTextBox(string label)
        {
            return new TextBox
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right, BorderStyle = BorderStyle.FixedSingle,
                Margin = Padding.Empty, BackColor = Inset, ForeColor = White,
                Font = new Font("Segoe UI", 12f), AccessibleName = label
            };
        }

        private static Button CreateButton(string label, bool primary)
        {
            var button = new Button
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right, Height = 35,
                Margin = new Padding(0, 0, 4, 0), BackColor = primary ? Blue : Inset,
                ForeColor = White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
                Text = label, UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }
    }
}
