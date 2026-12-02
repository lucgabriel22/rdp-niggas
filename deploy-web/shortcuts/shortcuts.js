(() => {
    'use strict';

    const connected = 'CONNECTED'; // ManagedClientState.ConnectionState
    const snipKeys = [0xffeb, 0xffe1, 0x73]; // Super_L, Shift_L, s
    let consumeKeyUp = false;

    function getManagedClient() {
        if (!location.hash.startsWith('#/client/')) return null;
        const main = document.querySelector('.client-main');
        return main && window.angular?.element(main).isolateScope()?.client;
    }

    function capture() {
        const managed = getManagedClient();
        if (managed?.clientState?.connectionState !== connected) return false;
        for (const key of snipKeys) managed.client.sendKeyEvent(true, key);
        for (const key of snipKeys.slice().reverse()) managed.client.sendKeyEvent(false, key);
        return true;
    }

    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'espaco-remote-capture';
    button.textContent = 'Capturar tela';
    button.title = 'Abre a captura no Windows remoto (F8)';
    button.setAttribute('aria-keyshortcuts', 'F8');
    button.addEventListener('click', () => {
        if (capture()) button.blur();
    });

    function refresh() {
        if (getManagedClient()?.clientState?.connectionState === connected) {
            if (!button.isConnected) document.body.append(button);
        } else {
            button.remove();
        }
    }

    window.addEventListener('keydown', event => {
        if (event.key !== 'F8' || event.ctrlKey || event.altKey ||
            event.shiftKey || event.metaKey || event.isComposing) return;
        if (event.repeat ? !consumeKeyUp : !capture()) return;
        consumeKeyUp = true;
        event.preventDefault();
        event.stopImmediatePropagation();
    }, true);

    window.addEventListener('keyup', event => {
        if (event.key !== 'F8' || !consumeKeyUp) return;
        consumeKeyUp = false;
        event.preventDefault();
        event.stopImmediatePropagation();
    }, true);
    window.addEventListener('blur', () => { consumeKeyUp = false; });
    window.addEventListener('hashchange', refresh);
    window.setInterval(refresh, 500);
})();
