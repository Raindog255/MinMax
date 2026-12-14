// Development service worker: cache a small set of static shell assets for offline reopen,
// but keep app code/network-first so local edits still show up after refresh.
const STATIC_CACHE = 'minmax-static-v2';
const STATIC_ASSETS = [
  './',
  './index.html',
  './manifest.webmanifest',
  './css/app.css',
  './favicon.png',
  './icon-192.png',
  './icon-512.png',
  './icon-192-maskable.png',
  './icon-512-maskable.png',
  './js/lib/chart.umd.min.js',
  './js/charts.js',
  './js/workoutRunner.js',
  './js/pwaInstall.js'
];

self.addEventListener('install', event => {
  event.waitUntil(
    caches.open(STATIC_CACHE)
      .then(cache => cache.addAll(STATIC_ASSETS))
      .then(() => self.skipWaiting())
      .catch(() => self.skipWaiting())
  );
});

self.addEventListener('activate', event => {
  event.waitUntil((async () => {
    const keys = await caches.keys();
    await Promise.all(keys.filter(key => key.startsWith('minmax-static-') && key !== STATIC_CACHE).map(key => caches.delete(key)));
    await self.clients.claim();
  })());
});

self.addEventListener('fetch', event => {
  const request = event.request;
  if (request.method !== 'GET') {
    return;
  }

  const url = new URL(request.url);
  const isStatic = STATIC_ASSETS.some(asset => url.pathname.endsWith(asset.replace('./', '/')))
    || url.pathname.endsWith('.png')
    || url.pathname.endsWith('.webmanifest')
    || url.pathname.endsWith('/css/app.css');

  if (!isStatic) {
    event.respondWith(fetch(request));
    return;
  }

  event.respondWith((async () => {
    const cached = await caches.match(request);
    try {
      const fresh = await fetch(request);
      const cache = await caches.open(STATIC_CACHE);
      cache.put(request, fresh.clone());
      return fresh;
    } catch {
      if (cached) {
        return cached;
      }
      throw new Error('Offline and not cached: ' + request.url);
    }
  })());
});
