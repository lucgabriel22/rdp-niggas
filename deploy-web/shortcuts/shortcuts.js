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

    const rdpRoute = '#/client/' + btoa('Computador\x00c\x00json').replace(/=+$/, '');
    const sound = document.createElement('button');
    sound.type = 'button';
    sound.className = 'espaco-remote-capture espaco-remote-sound';
    sound.textContent = 'Ativar som';
    sound.setAttribute('aria-live', 'polite');
    sound.addEventListener('click', async () => {
        try {
            const audio = window.Guacamole?.AudioContextFactory?.getAudioContext();
            if (!audio) throw new Error('Web Audio unavailable');
            await audio.resume();
            sound.textContent = audio.state === 'running' ? 'Som liberado no navegador' : 'Tentar ativar som';
        } catch {
            sound.textContent = 'Tentar ativar som';
        }
    });

    function refresh() {
        const active = getManagedClient()?.clientState?.connectionState === connected;
        if (active) {
            if (!button.isConnected) document.body.append(button);
        } else {
            button.remove();
        }
        const route = location.hash.split(/[?&]/)[0].replace(/=+$/, '');
        if (active && route === rdpRoute) {
            if (!sound.isConnected) document.body.append(sound);
        } else {
            sound.remove();
            sound.textContent = 'Ativar som';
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
