// Development service worker: network-first, no offline cache (so edits show up immediately).
// Still registers a fetch handler so Chromium can treat the app as installable on localhost.
self.addEventListener('install', event => {
  self.skipWaiting();
});

self.addEventListener('activate', event => {
  event.waitUntil(self.clients.claim());
});

self.addEventListener('fetch', event => {
  event.respondWith(fetch(event.request));
});
