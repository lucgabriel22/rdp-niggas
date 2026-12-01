# Implantação do portal

## Pré-requisitos

VPS Linux com Docker Compose, systemd, Nginx, socat, OpenSSH e Node.js 22 ou superior. Use um domínio próprio com certificado TLS válido. No PC Windows, use uma edição que possa hospedar RDP e instale TightVNC Server se quiser capturar os monitores físicos.

## VPS

1. Copie a pasta `deploy-web` para `/opt/espaco-remote`. Copie `.env.example` para `/etc/espaco-remote/credentials.env` com proprietário root e modo 600. Preencha a origem HTTPS, o usuário, a chave JSON gerada com `openssl rand -hex 16`, o SHA-256 hexadecimal do certificado efetivamente servido pelo RDP e, para monitores físicos, a senha VNC do Windows. O certificado RDP deve permanecer válido e seu hash deve ser atualizado se ele mudar.
2. Gere os JARs das extensões com `pwsh -File deploy-web/Build-Extensions.ps1` antes da cópia, ou dentro da pasta instalada. Inclua `guac-home/extensions` na instalação. A extensão de monitores contém uma geometria de exemplo que deve ser conferida no Windows antes do empacotamento. O atalho F2 abre a página oficial do VirusTotal em outra guia.
3. Em `/opt/espaco-remote`, execute `docker compose --env-file /etc/espaco-remote/credentials.env up -d`. Instale os arquivos `.service` em `/etc/systemd/system/` e execute `systemctl daemon-reload`. Confirme que `/usr/local/bin/node` existe, ou ajuste o caminho no serviço. Habilite e inicie `espaco-token`, `espaco-guac-relay` e, quando usar VNC, `espaco-guac-monitors`.
4. Copie apenas `index.html` para `/opt/espaco-remote/public/`. Adapte [nginx-site.conf.example](../deploy-web/nginx-site.conf.example) com o domínio e certificado. Instale `nginx-map.conf` no contexto HTTP, normalmente em `/etc/nginx/conf.d/`. Crie `/etc/espaco-remote/portal.htpasswd` com o usuário definido em `PORTAL_USER` e uma senha exclusiva. Execute `nginx -t` antes de recarregar. Se a senha VNC estiver vazia, retire o link **Monitores físicos** do HTML servido.
5. Se houver firewall filtrando a ponte Docker, permita apenas a origem `172.29.243.3` pela interface `espaco-guac0` até `172.29.243.1`, portas TCP 43389 e 45900. Abra para a internet somente as portas de administração e web previstas na sua infraestrutura.

## Windows e SSH

1. Habilite a Área de Trabalho Remota com NLA e dê permissão a uma conta Windows autorizada. Mantenha o serviço RDP fora da internet pública.
2. Para monitores físicos, configure TightVNC Server em modo de aplicação, no login do usuário do Windows. Use porta 45900, autenticação VNC, conexões locais permitidas e somente loopback. Desative o servidor HTTP do TightVNC. Confirme com `Get-NetTCPConnection -State Listen -LocalPort 45900` que a escuta está em `127.0.0.1`.
3. Crie uma conta SSH dedicada na VPS com autenticação somente por chave. Use o modelo [sshd-bridge.conf.example](../deploy-web/sshd-bridge.conf.example). Cadastre somente a chave pública do Windows em `authorized_keys`, com opções `restrict,port-forwarding,permitlisten="127.0.0.1:43389",permitlisten="127.0.0.1:45900"`. Verifique o resultado com `sshd -t` antes de recarregar o serviço.
4. No Windows, confira a impressão digital SSH da VPS por um canal confiável e adicione a chave do servidor ao arquivo known_hosts. Abra a ponte com `ssh -N -T -i CAMINHO_DA_CHAVE -o StrictHostKeyChecking=yes -o ExitOnForwardFailure=yes -o ServerAliveInterval=20 -o ServerAliveCountMax=3 -R 127.0.0.1:43389:127.0.0.1:3389 -R 127.0.0.1:45900:127.0.0.1:45900 espaco-ponte@VPS`. Use uma tarefa no login do usuário para reiniciar a ponte em caso de queda. Para uma instalação só com RDP, omita o segundo encaminhamento e deixe a senha VNC vazia.
5. No console local, use `[Windows.Forms.Screen]::AllScreens` após `Add-Type -AssemblyName System.Windows.Forms` para obter os limites. Consulte `WmiMonitorID` no namespace `root/wmi` para os modelos. Em `monitors/monitors.js`, configure a lista e o tamanho total esperado. As coordenadas começam no canto superior esquerdo do framebuffer VNC. A seleção individual fica desativada se a geometria recebida diferir. Reempacote o JAR e reinicie o contêiner Guacamole para aplicar.

## Verificação

- Sem autenticação, a raiz, `/guacamole/api/tokens` e `/guacamole/websocket-tunnel` devem responder 401.
- No VPS, `ss -ltn` deve mostrar os encaminhamentos SSH em loopback e os relays apenas na ponte privada. Confira a escuta do VNC também no Windows.
- Em outro computador, entre no portal e teste o login do Windows na sessão RDP. Para monitores, teste alternância, clique em cada tela, redimensionamento e reconexão. Em modo de monitores físicos o controle acontece na sessão de console do computador.
- Se a captura estiver lenta, monitore consumo do guacd, latência e volume transferido. A conexão de monitores usa cor de 16 bits para reduzir o tráfego e prioriza a codificação Tight para diminuir o tempo até a primeira imagem.
