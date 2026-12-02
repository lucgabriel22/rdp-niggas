# Acesso Remoto

Portal para acessar um computador Windows autorizado pelo navegador. Abra **Monitores físicos** para controlar a área de trabalho da sessão local ou **Sessão RDP** para conectar pelo serviço de Área de Trabalho Remota do Windows.

| Parte | Arquivos |
| --- | --- |
| Portal e implantação | [deploy-web](deploy-web/) |
| Procedimento de transferência | [docs/IMPLANTACAO.md](docs/IMPLANTACAO.md) |
| Instruções para Codex | [AGENTS.md](AGENTS.md) |
| Cliente Windows independente | [Program.cs](Program.cs), [MainWindow.cs](MainWindow.cs), [RdpView.cs](RdpView.cs) |

O portal usa Nginx com HTTPS e autenticação, Apache Guacamole, Docker Compose e uma ponte SSH iniciada pelo Windows. O computador de onde se acessa precisa apenas de um navegador.

Na sessão remota, pressione **F8** ou clique em **Capturar tela** para abrir a Ferramenta de Captura do Windows remoto. O computador de origem pode interceptar o atalho físico **Win + Shift + S**.

Para ouvir o áudio do Windows no navegador, abra **Sessão RDP** e clique em **Ativar som**. Se a sessão continuar silenciosa, confira o volume do navegador e a saída **Áudio Remoto** nas configurações de som do Windows da sessão.

## Começar pelo Codex

Abra a raiz do repositório no Codex e peça:

> Leia AGENTS.md e docs/IMPLANTACAO.md. Prepare o portal para meu computador Windows e minha VPS. Use as credenciais que eu configurar localmente, identifique meus monitores e execute os testes de ponta a ponta após a implantação.

Tenha em mãos o domínio próprio, acesso administrativo à VPS e acesso local ao PC Windows. Use credenciais novas para a instalação.

## Compilar o cliente Windows

No Windows, execute `powershell -NoProfile -File .\Compilar.ps1`. O script usa o compilador do .NET Framework instalado no sistema e gera `AcessoRemoto.exe`. Esse executável é independente do portal.
