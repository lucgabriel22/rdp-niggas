(() => {
  'use strict';

  window.addEventListener('keydown', event => {
    if (!location.hash.startsWith('#/client/') || event.key !== 'F2' ||
        event.repeat || event.isComposing || event.ctrlKey || event.altKey ||
        event.shiftKey || event.metaKey) return;

    event.preventDefault();
    event.stopImmediatePropagation();
    window.open('https://www.virustotal.com/', '_blank', 'noopener,noreferrer');
  }, true);
})();
