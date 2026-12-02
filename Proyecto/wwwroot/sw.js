const CACHE_PREFIX = "programas-sociales-";
const STATIC_CACHE = `${CACHE_PREFIX}static-v3`;
const DYNAMIC_CACHE = `${CACHE_PREFIX}dynamic-v3`;
const CREATE_FORM_PATH = "/Beneficiarios/Create";
const STATIC_ASSETS = [
    "/manifest.webmanifest",
    "/offline.html",
    "/css/site.css",
    "/js/site.js",
    "/lib/bootstrap/dist/css/bootstrap.min.css",
    "/lib/bootstrap/dist/js/bootstrap.bundle.min.js",
    "/lib/jquery/dist/jquery.min.js",
    "/lib/jquery-validation/dist/jquery.validate.min.js",
    "/lib/jquery-validation-unobtrusive/dist/jquery.validate.unobtrusive.min.js",
    "/img/hero.svg",
    "/img/escudo-huamanga.png",
    "/img/icon-180.png",
    "/img/icon-192.png",
    "/img/icon-512.png",
    "/img/icon-maskable-512.png"
];

self.addEventListener("install", (event) => {
    event.waitUntil(
        caches.open(STATIC_CACHE)
            .then((cache) => cache.addAll(STATIC_ASSETS))
            .then(() => self.skipWaiting())
    );
});

self.addEventListener("activate", (event) => {
    event.waitUntil(
        caches.keys()
            .then((keys) => Promise.all(keys
                .filter((key) => key.startsWith(CACHE_PREFIX)
                    && key !== STATIC_CACHE
                    && key !== DYNAMIC_CACHE)
                .map((key) => caches.delete(key))))
            .then(() => self.clients.claim())
    );
});

self.addEventListener("message", (event) => {
    if (event.data?.type === "CACHE_CREATE_FORM") {
        event.waitUntil(cacheCreateForm());
        return;
    }

    if (event.data?.type !== "CLEAR_PRIVATE_CACHE") {
        return;
    }

    event.waitUntil(
        caches.keys()
            .then((keys) => Promise.all(keys
                .filter((key) => key.startsWith(`${CACHE_PREFIX}dynamic-`))
                .map((key) => caches.delete(key))))
            .then(() => {
                if (event.ports[0]) {
                    event.ports[0].postMessage({ cleared: true });
                }
            })
    );
});

async function cacheCreateForm() {
    try {
        const existing = await caches.match(CREATE_FORM_PATH);
        if (existing) {
            return;
        }

        const response = await fetch(CREATE_FORM_PATH, {
            credentials: "same-origin",
            cache: "no-store",
            headers: { "X-Offline-Form-Cache": "1" }
        });
        if (response.ok
            && !response.redirected
            && response.headers.get("content-type")?.includes("text/html")) {
            const cache = await caches.open(DYNAMIC_CACHE);
            await cache.put(CREATE_FORM_PATH, response);
        }
    } catch (error) {
        console.warn("No se pudo precargar el formulario offline.", error);
    }
}

self.addEventListener("fetch", (event) => {
    const request = event.request;
    if (request.method !== "GET") {
        return;
    }

    const url = new URL(request.url);
    if (url.origin !== self.location.origin) {
        return;
    }

    if (request.mode === "navigate") {
        event.respondWith(fetchPage(request, url));
        return;
    }

    if (STATIC_ASSETS.includes(url.pathname)) {
        event.respondWith(fetchStatic(request));
    }
});

async function fetchPage(request, url) {
    const cacheableForm = url.pathname === CREATE_FORM_PATH
        && request.headers.get("X-Offline-Form-Cache") === "1";
    let response;
    try {
        response = await fetch(request);
    } catch {
        if (url.pathname === CREATE_FORM_PATH) {
            const registrationPage = await caches.match(CREATE_FORM_PATH);
            if (registrationPage) {
                return registrationPage;
            }
        }

        return (await caches.match("/offline.html"))
            || new Response("Sin conexión", {
                status: 503,
                headers: { "Content-Type": "text/plain; charset=utf-8" }
            });
    }

    if (cacheableForm
        && response.ok
        && !response.redirected
        && response.headers.get("content-type")?.includes("text/html")) {
        try {
            const cache = await caches.open(DYNAMIC_CACHE);
            await cache.put(CREATE_FORM_PATH, response.clone());
        } catch (error) {
            console.warn("No se pudo actualizar el formulario offline.", error);
        }
    }
    return response;
}

async function fetchStatic(request) {
    let response;
    try {
        response = await fetch(request);
    } catch (error) {
        const cached = await caches.match(request, { ignoreSearch: true });
        if (cached) {
            return cached;
        }
        throw error;
    }

    if (response.ok && response.type === "basic") {
        try {
            const cache = await caches.open(STATIC_CACHE);
            await cache.put(request, response.clone());
        } catch (error) {
            console.warn("No se pudo actualizar un recurso estático offline.", error);
        }
    }
    return response;
}
