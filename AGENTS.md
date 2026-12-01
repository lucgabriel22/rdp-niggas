# Instruções para agentes

- Comece em [README.md](README.md) e [docs/IMPLANTACAO.md](docs/IMPLANTACAO.md).
- Trate cliente desktop e portal como produtos independentes. O portal entra por `deploy-web/index.html`; a emissão de sessão está em `deploy-web/token.mjs`.
- Resolva domínio, conta de acesso, certificado RDP, chave SSH e senha VNC no ambiente do operador. Mantenha os dados de implantação fora do Git e fora da conversa.
- Para monitores, leia a geometria e os modelos na sessão de console do Windows. A extensão trabalha com coordenadas relativas ao framebuffer VNC completo. Confira recorte e posição do ponteiro ao redimensionar a janela.
- Mantenha os sockets SSH, VNC, RDP, Guacamole e do serviço de token com o escopo de rede documentado. Nginx deve autenticar as páginas, APIs e o túnel.
- Verifique a sintaxe JavaScript, compile o cliente se alterá-lo e execute o roteiro de verificação da implantação. Informe separadamente os resultados que dependem de um segundo computador.
