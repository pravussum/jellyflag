/* JellyFlag client: adds language flag badges to poster cards (bottom-left). */
(function () {
    'use strict';

    // Base of the plugin endpoints, derived from where this script was loaded from (works with a custom base URL).
    var scriptSrc = (document.currentScript && document.currentScript.src) || '';
    var base = scriptSrc.substring(0, scriptSrc.lastIndexOf('/') + 1);
    if (!base) { return; }

    var CARD_TYPES = { Movie: 1, Episode: 1, Video: 1, MusicVideo: 1 };
    var cache = {};          // id -> [{language, flag}] (empty array = none)
    var pending = {};        // id -> [card elements waiting for result]
    var timer = null;

    var style = document.createElement('style');
    style.textContent =
        '.jellyflag-badge{position:absolute;bottom:.6em;left:.4em;z-index:2;display:flex;gap:3px;pointer-events:none}' +
        '.jellyflag-badge img{width:1.6em;height:1.2em;object-fit:cover;border-radius:2px;' +
        'box-shadow:0 0 0 1px rgba(0,0,0,.45),0 1px 3px rgba(0,0,0,.6)}';
    document.head.appendChild(style);

    function token() {
        try { return window.ApiClient && window.ApiClient.accessToken(); } catch (e) { return null; }
    }

    function render(card, flags) {
        var host = card.querySelector('.cardScalable');
        if (!host || host.querySelector('.jellyflag-badge') || !flags.length) { return; }
        var badge = document.createElement('div');
        badge.className = 'jellyflag-badge';
        flags.forEach(function (f) {
            var img = document.createElement('img');
            // Jellyfin serializes PascalCase; accept camelCase too.
            var flag = f.Flag || f.flag, lang = f.Language || f.language;
            img.src = base + 'flags/' + encodeURIComponent(flag) + '.svg';
            img.alt = lang;
            img.title = lang;
            img.loading = 'lazy';
            badge.appendChild(img);
        });
        host.appendChild(badge);
    }

    function flush() {
        timer = null;
        var ids = Object.keys(pending);
        var t = token();
        if (!ids.length) { return; }
        if (!t) { timer = setTimeout(flush, 500); return; } // not logged in / ApiClient not ready yet
        var batch = pending;
        pending = {};
        var all = Object.keys(batch);
        for (var i = 0; i < all.length; i += 100) {
            (function (chunk) {
                fetch(base + 'Languages?ids=' + chunk.join(','), {
                    headers: { 'Authorization': 'MediaBrowser Token="' + t + '"' }
                }).then(function (r) { return r.ok ? r.json() : {}; })
                  .catch(function () { return {}; })
                  .then(function (map) {
                      chunk.forEach(function (id) {
                          var flags = map[id.replace(/-/g, '')] || [];
                          cache[id] = flags;
                          batch[id].forEach(function (card) { render(card, flags); });
                      });
                  });
            })(all.slice(i, i + 100));
        }
    }

    function handle(card) {
        if (card.__jellyflag) { return; }
        var id = card.getAttribute('data-id');
        if (!id || !CARD_TYPES[card.getAttribute('data-type')]) { return; }
        card.__jellyflag = true;
        if (cache[id]) { render(card, cache[id]); return; }
        (pending[id] = pending[id] || []).push(card);
        if (!timer) { timer = setTimeout(flush, 150); }
    }

    function scan(root) {
        if (root.nodeType !== 1) { return; }
        if (root.matches && root.matches('.card[data-id]')) { handle(root); }
        var cards = root.querySelectorAll ? root.querySelectorAll('.card[data-id]') : [];
        for (var i = 0; i < cards.length; i++) { handle(cards[i]); }
    }

    new MutationObserver(function (mutations) {
        mutations.forEach(function (m) {
            for (var i = 0; i < m.addedNodes.length; i++) { scan(m.addedNodes[i]); }
        });
    }).observe(document.body, { childList: true, subtree: true });

    scan(document.body);
})();
