(() => {
    'use strict';

    const connectionId = btoa('Monitores\x00c\x00json').replace(/=+$/, '');
    const displays = [
        { name: 'Monitor 1 · Samsung LF24T35', x: 0, y: 0, width: 1920, height: 1080 },
        { name: 'Monitor 2 · Samsung S24D332', x: 1920, y: 1, width: 1920, height: 1080 }
    ];
    let active = null;

    function mount(main, managed) {
        const display = managed.client.getDisplay();
        const properties = managed.clientProperties;
        const label = document.createElement('label');
        label.className = 'espaco-monitor-bar';
        label.append('Tela');
        const select = document.createElement('select');
        select.append(new Option('Todos os monitores', ''));
        displays.forEach((monitor, index) => select.append(new Option(monitor.name, index)));
        label.append(select);
        document.body.append(label);

        function update() {
            const width = display.getWidth();
            const height = display.getHeight();
            const matchesLayout = width === 3840 && height === 1081;
            for (const option of Array.from(select.options).slice(1)) option.disabled = !matchesLayout;
            if (!matchesLayout) select.value = '';
            const monitor = select.value === '' ? null : displays[Number(select.value)];
            const view = monitor || { x: 0, y: 0, width, height };
            if (!view.width || !view.height || !main.clientWidth || !main.clientHeight) return;
            const scale = Math.min(main.clientWidth / view.width, main.clientHeight / view.height);
            properties.autoFit = !monitor;
            properties.scale = scale;
            display.scale(scale);
            main.classList.toggle('espaco-monitor-crop', Boolean(monitor));
            if (!monitor) return;
            main.scrollLeft = 0;
            main.scrollTop = 0;
            main.style.setProperty('--espaco-monitor-left', `${(main.clientWidth - view.width * scale) / 2 - view.x * scale}px`);
            main.style.setProperty('--espaco-monitor-top', `${(main.clientHeight - view.height * scale) / 2 - view.y * scale}px`);
            const clip = [view.y, width - view.x - view.width, height - view.y - view.height, view.x];
            main.style.setProperty('--espaco-monitor-clip', clip.map(edge => `${edge * scale}px`).join(' '));
        }

        const observer = new ResizeObserver(update);
        observer.observe(main);
        observer.observe(display.getElement());
        select.addEventListener('change', update);
        update();
        return {
            main, managed,
            remove() {
                observer.disconnect();
                main.classList.remove('espaco-monitor-crop');
                label.remove();
            }
        };
    }

    function bind() {
        const hash = location.hash.split(/[?&]/)[0].replace(/=+$/, '');
        const main = hash === '#/client/' + connectionId ? document.querySelector('.client-main') : null;
        const managed = main && window.angular?.element(main).isolateScope()?.client;
        if (active && (active.main !== main || active.managed !== managed)) {
            active.remove();
            active = null;
        }
        if (!active && managed?.client) active = mount(main, managed);
    }

    window.setInterval(bind, 500);
    window.addEventListener('hashchange', bind);
})();
