/* Odak · 25/5 — hızlı açılış + çevrimdışı önbellek
 *
 * Strateji:
 *   - Kabuk (html, manifest, ikonlar): cache-first, ağa hiç çıkılmaz -> açılış anında.
 *   - Güncelleme: dosyalar arka planda sessizce tazelenir (stale-while-revalidate),
 *     bir sonraki açılışta yeni sürüm gelir; sayaç beklerken takılmaz.
 *   - İlk kurulumda tek tek eklenir; biri yavaşlarsa hepsi düşmez.
 *   - Gezinme istekleri her zaman önbellekten yanıtlanır -> GitHub Pages'in
 *     600 sn'lik gecikmesi ve yavaş 3G beklemesi devre dışı.
 */
const VERSION = 'v2';
const CACHE = 'odak-' + VERSION;
const SHELL = [
  './',
  './index.html',
  './manifest.webmanifest',
  './icons/icon-180.png',
  './icons/icon-192.png',
  './icons/icon-512.png',
  './icons/icon-maskable-512.png'
];
const SHELL_URLS = new Set(SHELL.map((p) => new URL(p, self.registration.scope).href));

self.addEventListener('install', (e) => {
  e.waitUntil(
    caches.open(CACHE).then(async (c) => {
      // Paralel ekleme; tek bir dosya hata verirse kurulum yine de tamamlanır.
      await Promise.all(SHELL.map((p) => c.add(new Request(p, { cache: 'reload' })).catch(() => {})));
      await self.skipWaiting();
    })
  );
});

self.addEventListener('activate', (e) => {
  e.waitUntil(
    caches.keys()
      .then((keys) => Promise.all(keys.filter((k) => k !== CACHE).map((k) => caches.delete(k))))
      .then(() => self.clients.claim())
  );
});

self.addEventListener('message', (e) => {
  if (e.data === 'skip-waiting') self.skipWaiting();
});

function refresh(cache, req) {
  // Arka planda sessiz tazeleme; kullanıcıyı bekletmez.
  fetch(req, { cache: 'no-cache' })
    .then((res) => {
      if (res && res.ok && res.type !== 'opaque') cache.put(req, res.clone()).catch(() => {});
    })
    .catch(() => {});
}

self.addEventListener('fetch', (e) => {
  const req = e.request;
  if (req.method !== 'GET') return;

  const url = new URL(req.url);
  if (url.origin !== self.location.origin) return; // dış istekler: dokunma

  // Sayfa açılışı: önbellekten anında, yoksa ağdan.
  if (req.mode === 'navigate') {
    e.respondWith(
      caches.open(CACHE).then(async (c) => {
        const hit = (await c.match('./index.html')) || (await c.match('./'));
        if (hit) return hit;
        try {
          const res = await fetch(req);
          if (res && res.ok) c.put('./index.html', res.clone()).catch(() => {});
          return res;
        } catch {
          return new Response('Çevrimdışısın ve önbellek boş.', { status: 503, headers: { 'Content-Type': 'text/plain; charset=utf-8' } });
        }
      })
    );
    return;
  }

  // Kabuk dosyaları: cache-first, arka planda tazele.
  if (SHELL_URLS.has(url.href) || SHELL_URLS.has(url.href.replace(/index\.html$/, ''))) {
    e.respondWith(
      caches.open(CACHE).then(async (c) => {
        const hit = await c.match(req, { ignoreSearch: true });
        if (hit) { refresh(c, req); return hit; }
        try {
          const res = await fetch(req);
          if (res && res.ok) c.put(req, res.clone()).catch(() => {});
          return res;
        } catch {
          return hit || Response.error();
        }
      })
    );
    return;
  }

  // Diğer aynı-köken istekler: ağ, olmazsa önbellek.
  e.respondWith(
    fetch(req)
      .then((res) => {
        if (res && res.ok) { const copy = res.clone(); caches.open(CACHE).then((c) => c.put(req, copy)).catch(() => {}); }
        return res;
      })
      .catch(() => caches.match(req))
  );
});
