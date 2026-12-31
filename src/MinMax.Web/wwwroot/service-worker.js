// Development service worker: cache shell + Blazor framework assets for offline reopen.
// Network-first so local rebuilds still win when online. API calls are never cached.
const STATIC_CACHE = 'minmax-static-v3';
const STATIC_ASSETS = [
  './',
  './index.html',
  './manifest.webmanifest',
  './css/app.css',
  './fonts/archivo-var.woff2',
  './favicon.png',
  './icon-192.png',
  './icon-512.png',
  './icon-192-maskable.png',
  './icon-512-maskable.png',
  './js/ui.js',
  './js/lib/chart.umd.min.js',
  './js/charts.js',
  './js/workoutRunner.js',
  './js/pwaInstall.js',
  './appsettings.json'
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
    await Promise.all(
      keys
        .filter(key => key.startsWith('minmax-static-') && key !== STATIC_CACHE)
        .map(key => caches.delete(key))
    );
    await self.clients.claim();
  })());
});

self.addEventListener('fetch', event => {
  const request = event.request;
  if (request.method !== 'GET') {
    return;
  }

  const url = new URL(request.url);
  if (url.origin !== self.location.origin) {
    // Cross-origin (API on :5080): network only — no offline API.
    return;
  }

  const path = url.pathname;
  const isNavigation = request.mode === 'navigate';
  const isFramework = path.includes('/_framework/');
  const isStatic =
    isNavigation
    || isFramework
    || STATIC_ASSETS.some(asset => path.endsWith(asset.replace('./', '/')))
    || path.endsWith('.png')
    || path.endsWith('.webmanifest')
    || path.endsWith('.css')
    || path.endsWith('.js')
    || path.endsWith('.wasm')
    || path.endsWith('.dll')
    || path.endsWith('.json')
    || path.endsWith('.woff')
    || path.endsWith('.woff2');

  if (!isStatic) {
    event.respondWith(fetch(request));
    return;
  }

  event.respondWith((async () => {
    const cacheKey = isNavigation ? './index.html' : request;
    const cached = await caches.match(cacheKey);
    try {
      const fresh = await fetch(request);
      if (fresh.ok) {
        const cache = await caches.open(STATIC_CACHE);
        cache.put(cacheKey, fresh.clone());
      }
      return fresh;
    } catch {
      if (cached) {
        return cached;
      }
      throw new Error('Offline and not cached: ' + request.url);
    }
  })());
});
