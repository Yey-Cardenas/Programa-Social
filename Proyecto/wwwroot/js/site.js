(() => {
    const shell = document.querySelector(".worker-layout--with-sidebar[data-worker-layout]");
    if (!shell) {
        return;
    }

    const sidebar = shell.querySelector("[data-worker-sidebar]");
    const main = shell.querySelector(".worker-layout-main");
    const desktopToggle = shell.querySelector("[data-sidebar-collapse]");
    const mobileClose = shell.querySelector("[data-sidebar-close]");
    const mobileToggles = [...shell.querySelectorAll("[data-sidebar-mobile-toggle]")];
    const backdrop = shell.querySelector("[data-sidebar-backdrop]");
    const mobileViewport = window.matchMedia("(max-width: 767.98px)");
    let mobileOpen = false;

    if (!sidebar || !main || !backdrop || mobileToggles.length === 0) {
        return;
    }

    const updateDesktopToggle = () => {
        if (!desktopToggle) {
            return;
        }

        const expanded = !shell.classList.contains("is-sidebar-collapsed");
        const label = expanded ? "Contraer menú lateral" : "Expandir menú lateral";
        desktopToggle.setAttribute("aria-expanded", String(expanded));
        desktopToggle.setAttribute("aria-label", label);
        desktopToggle.title = label;
    };

    const updateMobileState = () => {
        const isMobile = mobileViewport.matches;
        const isOpen = isMobile && mobileOpen;
        shell.classList.toggle("is-mobile-open", isOpen);
        backdrop.hidden = !isOpen;
        document.body.classList.toggle("worker-sidebar-open", isOpen);
        sidebar.setAttribute("aria-hidden", String(isMobile && !isOpen));

        if (isMobile && !isOpen) {
            sidebar.setAttribute("inert", "");
        } else {
            sidebar.removeAttribute("inert");
        }

        if (isOpen) {
            main.setAttribute("inert", "");
        } else {
            main.removeAttribute("inert");
        }

        mobileToggles.forEach((toggle) => {
            toggle.setAttribute("aria-expanded", String(isOpen));
            const label = isOpen ? "Cerrar menú de módulos" : "Abrir menú de módulos";
            toggle.setAttribute("aria-label", label);
            toggle.title = label;
        });
        mobileClose?.setAttribute("aria-expanded", String(isOpen));
        updateDesktopToggle();
    };

    const setMobileOpen = (open, restoreFocus = false) => {
        if (!mobileViewport.matches) {
            return;
        }

        mobileOpen = open;
        updateMobileState();

        if (open) {
            (sidebar.querySelector(".worker-sidebar__link.active")
                ?? sidebar.querySelector(".worker-sidebar__link"))?.focus();
        } else if (restoreFocus) {
            mobileToggles[0]?.focus();
        }
    };

    const desktopSidebarStorageKey = "programa-social-worker-sidebar-collapsed";

    // Recuperar el estado guardado al entrar en cualquier módulo.
    try {
        if (window.localStorage.getItem(desktopSidebarStorageKey) === "true") {
            shell.classList.add("is-sidebar-collapsed");
        }
    } catch (error) {
        console.warn("No se pudo recuperar el estado de la barra lateral.", error);
    }

    desktopToggle?.addEventListener("click", () => {
        if (mobileViewport.matches) {
            return;
        }

        shell.classList.toggle("is-sidebar-collapsed");

        // Guardar el estado para conservarlo al navegar entre módulos.
        try {
            window.localStorage.setItem(
                desktopSidebarStorageKey,
                String(shell.classList.contains("is-sidebar-collapsed"))
            );
        } catch (error) {
            console.warn("No se pudo guardar el estado de la barra lateral.", error);
        }

        updateDesktopToggle();
    });

    mobileToggles.forEach((toggle) => {
        toggle.addEventListener("click", () => setMobileOpen(!mobileOpen, mobileOpen));
    });
    mobileClose?.addEventListener("click", () => setMobileOpen(false, true));
    backdrop.addEventListener("click", () => setMobileOpen(false, true));
    sidebar.querySelectorAll(".worker-sidebar__link").forEach((link) => {
        link.addEventListener("click", () => setMobileOpen(false));
    });
    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape" && mobileViewport.matches && mobileOpen) {
            setMobileOpen(false, true);
        }
    });

    const handleViewportChange = () => {
        if (!mobileViewport.matches) {
            mobileOpen = false;
        }
        updateMobileState();
    };
    if (typeof mobileViewport.addEventListener === "function") {
        mobileViewport.addEventListener("change", handleViewportChange);
    } else {
        mobileViewport.addListener(handleViewportChange);
    }
    updateMobileState();
})();

(() => {
    const counters = document.querySelectorAll("[data-count]");
    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    const showValue = (counter, value) => {
        counter.textContent = value.toLocaleString("es");
    };

    counters.forEach((counter) => {
        const target = Number.parseInt(counter.dataset.count ?? "0", 10);
        if (!Number.isFinite(target)) {
            return;
        }

        if (reducedMotion || target === 0) {
            showValue(counter, target);
            return;
        }

        const animate = () => {
            const startedAt = performance.now();
            const duration = 1000;
            const frame = (now) => {
                const progress = Math.min((now - startedAt) / duration, 1);
                const eased = 1 - Math.pow(1 - progress, 3);
                showValue(counter, Math.round(target * eased));
                if (progress < 1) {
                    requestAnimationFrame(frame);
                }
            };

            counter.textContent = "0";
            requestAnimationFrame(frame);
        };

        if ("IntersectionObserver" in window) {
            const observer = new IntersectionObserver((entries) => {
                if (entries.some((entry) => entry.isIntersecting)) {
                    observer.disconnect();
                    animate();
                }
            }, { threshold: 0.25 });
            observer.observe(counter);
        } else {
            animate();
        }
    });
})();

(() => {
    const form = document.getElementById("beneficiario-create-form");
    if (!form) {
        return;
    }

    const panels = [...form.querySelectorAll("[data-wizard-panel]")];
    const indicators = [...form.querySelectorAll("[data-wizard-indicator]")];
    const progress = form.querySelector(".wizard-progress");
    const progressValue = form.querySelector(".wizard-progress-value");
    const stepNames = ["Identidad", "Ubicación y comité", "Programa", "Revisión y registro"];
    let activeStep = 0;

    const stepFields = (panel) => [...panel.querySelectorAll("input, select, textarea")]
        .filter((field) => field.type !== "hidden" && !field.disabled);

    const updateReview = () => {
        const values = {
            dni: form.elements.namedItem("Beneficiario.Dni")?.value.trim(),
            nombres: form.elements.namedItem("Beneficiario.Nombres")?.value.trim(),
            apellidos: form.elements.namedItem("Beneficiario.Apellidos")?.value.trim(),
            direccion: form.elements.namedItem("Beneficiario.Direccion")?.value.trim(),
            comite: form.elements.namedItem("Beneficiario.ComiteId")?.selectedOptions?.[0]?.textContent?.trim()
        };
        Object.entries(values).forEach(([key, value]) => {
            const target = form.querySelector(`[data-review="${key}"]`);
            if (target) {
                target.textContent = value || (key === "direccion" ? "No indicada" : "—");
            }
        });
    };

    const showStep = (index, focus = false) => {
        activeStep = Math.max(0, Math.min(index, panels.length - 1));
        panels.forEach((panel, panelIndex) => {
            panel.hidden = panelIndex !== activeStep;
        });
        indicators.forEach((indicator, indicatorIndex) => {
            const number = indicator.querySelector(".wizard-step-number");
            indicator.classList.toggle("active", indicatorIndex === activeStep);
            indicator.classList.toggle("completed", indicatorIndex < activeStep);
            indicator.classList.toggle("pending", indicatorIndex > activeStep);
            if (indicatorIndex === activeStep) {
                indicator.setAttribute("aria-current", "step");
            } else {
                indicator.removeAttribute("aria-current");
            }
            if (number) {
                number.textContent = indicatorIndex < activeStep ? "✓" : String(indicatorIndex + 1);
            }
        });
        form.querySelectorAll(".wizard-step-count").forEach((counter) => {
            counter.textContent = `Paso ${activeStep + 1} de ${panels.length}`;
            counter.hidden = false;
        });
        form.querySelectorAll("[data-wizard-previous]").forEach((button) => {
            button.hidden = activeStep === 0;
        });
        form.querySelectorAll("[data-wizard-next]").forEach((button) => {
            button.hidden = activeStep === panels.length - 1;
            if (activeStep < panels.length - 1) {
                button.textContent = `Siguiente: ${stepNames[activeStep + 1]}`;
            }
        });
        if (progress && progressValue) {
            progress.hidden = false;
            progress.setAttribute("aria-valuenow", String(activeStep + 1));
            progressValue.style.width = `${((activeStep + 1) / panels.length) * 100}%`;
        }
        updateReview();
        if (focus) {
            const firstField = stepFields(panels[activeStep])[0];
            if (firstField) {
                firstField.focus();
            } else {
                const heading = panels[activeStep].querySelector("h2");
                if (heading) {
                    heading.tabIndex = -1;
                    heading.focus();
                }
            }
        }
    };

    const validatePanel = (panel) => {
        const validator = window.jQuery
            ? window.jQuery(form).data("validator")
            : null;
        for (const field of stepFields(panel)) {
            const nativeValid = field.checkValidity();
            const unobtrusiveValid = !validator || validator.element(field);
            if (!nativeValid || !unobtrusiveValid) {
                field.reportValidity();
                field.focus();
                return false;
            }
        }
        return true;
    };

    form.classList.add("wizard-ready");
    form.noValidate = true;
    form.querySelector(".wizard-steps")?.removeAttribute("hidden");
    showStep(0);

    const firstInvalid = form.querySelector(
        ".input-validation-error, [aria-invalid='true']");
    if (firstInvalid) {
        const panel = firstInvalid.closest("[data-wizard-panel]");
        if (panel) {
            showStep(Number(panel.dataset.wizardPanel), true);
        }
    }

    form.querySelectorAll("[data-wizard-next]").forEach((button) => {
        button.addEventListener("click", () => {
            if (validatePanel(panels[activeStep])) {
                showStep(activeStep + 1, true);
            }
        });
    });
    form.querySelectorAll("[data-wizard-previous]").forEach((button) => {
        button.addEventListener("click", () => showStep(activeStep - 1, true));
    });

    form.addEventListener("submit", (event) => {
        for (let index = 0; index < panels.length; index++) {
            const validator = window.jQuery
                ? window.jQuery(form).data("validator")
                : null;
            const invalidField = stepFields(panels[index]).find((field) =>
                !field.checkValidity() || (validator && !validator.element(field)));
            if (invalidField) {
                event.preventDefault();
                showStep(index);
                invalidField.reportValidity();
                invalidField.focus();
                return;
            }
        }
    }, true);

    form.addEventListener("input", updateReview);
    form.addEventListener("change", updateReview);
    form.addEventListener("reset", () => {
        window.setTimeout(() => showStep(0), 0);
    });
})();

(() => {
    const databaseName = "programas-sociales-offline";
    const databaseVersion = 1;
    const registrationStore = "registrations";
    const connectionStatus = document.getElementById("connection-status");
    const pendingCount = document.getElementById("pending-sync-count");
    const pendingLink = document.querySelector(".pending-sync-link");
    const syncNowButton = document.getElementById("sync-now-button");
    const installButton = document.getElementById("install-app-button");
    const registrationForm = document.querySelector("[data-offline-registration]");
    const queueList = document.getElementById("offline-queue-list");
    const iosHint = document.getElementById("ios-install-hint");
    const iosRegistrationHint = document.getElementById("ios-install-instructions");
    let databasePromise;
    let offlineEnabled = false;
    let syncInProgress = false;
    let deferredInstallPrompt;
    let serviceWorkerRegistration;

    const crearIdLocal = () => {
        if (window.crypto?.randomUUID) {
            return window.crypto.randomUUID();
        }

        const bytes = new Uint8Array(16);
        if (window.crypto?.getRandomValues) {
            window.crypto.getRandomValues(bytes);
        } else {
            bytes.forEach((_, index) => {
                bytes[index] = Math.floor(Math.random() * 256);
            });
        }
        bytes[6] = (bytes[6] & 0x0f) | 0x40;
        bytes[8] = (bytes[8] & 0x3f) | 0x80;
        const hex = [...bytes].map((byte) => byte.toString(16).padStart(2, "0")).join("");
        return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-${hex.slice(12, 16)}-${hex.slice(16, 20)}-${hex.slice(20)}`;
    };

    const isIosSafari = () => {
        const userAgent = navigator.userAgent;
        const isIos = (
            /iPad|iPhone|iPod/.test(userAgent)
            || (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1)
        ) && !window.MSStream;
        return isIos && /Safari/.test(userAgent)
            && !/CriOS|FxiOS|EdgiOS|OPiOS/.test(userAgent);
    };

    const updateConnectionStatus = () => {
        if (connectionStatus) {
            connectionStatus.hidden = navigator.onLine;
        }
    };

    const notify = (selector, message, isError = false) => {
        const element = document.querySelector(selector);
        if (!element) {
            return;
        }
        element.textContent = message;
        element.hidden = false;
        element.classList.toggle("notice-success", !isError);
    };

    const showLoginPrompt = () => {
        const element = document.querySelector(
            "#offline-sync-error, #offline-registration-error, #offline-global-error");
        if (!element) {
            return;
        }
        element.replaceChildren(document.createTextNode("La sesión expiró. La cola se conserva; "));
        const loginLink = document.createElement("a");
        loginLink.href = "/Account/Login?returnUrl=%2FOffline%2FPendientes";
        loginLink.textContent = "inicia sesión para continuar";
        element.append(loginLink);
        element.hidden = false;
        element.classList.remove("notice-success");
    };

    const openDatabase = () => {
        if (databasePromise) {
            return databasePromise;
        }
        databasePromise = new Promise((resolve, reject) => {
            const request = indexedDB.open(databaseName, databaseVersion);
            request.onupgradeneeded = () => {
                const database = request.result;
                if (!database.objectStoreNames.contains(registrationStore)) {
                    database.createObjectStore(registrationStore, { keyPath: "localId" });
                }
            };
            request.onsuccess = () => resolve(request.result);
            request.onerror = () => reject(request.error);
            request.onblocked = () => reject(new Error("La base offline está bloqueada."));
        });
        return databasePromise;
    };

    const readQueue = async () => {
        const database = await openDatabase();
        return new Promise((resolve, reject) => {
            const transaction = database.transaction(registrationStore, "readonly");
            const request = transaction.objectStore(registrationStore).getAll();
            request.onsuccess = () => resolve(request.result.sort(
                (left, right) => left.createdAt.localeCompare(right.createdAt)));
            request.onerror = () => reject(request.error);
        });
    };

    const saveQueueItem = async (item) => {
        const database = await openDatabase();
        return new Promise((resolve, reject) => {
            const transaction = database.transaction(registrationStore, "readwrite");
            transaction.objectStore(registrationStore).put(item);
            transaction.oncomplete = () => resolve();
            transaction.onerror = () => reject(transaction.error);
            transaction.onabort = () => reject(transaction.error);
        });
    };

    const removeQueueItem = async (localId) => {
        const database = await openDatabase();
        return new Promise((resolve, reject) => {
            const transaction = database.transaction(registrationStore, "readwrite");
            transaction.objectStore(registrationStore).delete(localId);
            transaction.oncomplete = () => resolve();
            transaction.onerror = () => reject(transaction.error);
            transaction.onabort = () => reject(transaction.error);
        });
    };

    const clearQueue = async () => {
        if (!("indexedDB" in window)) {
            return;
        }
        const database = await openDatabase();
        await new Promise((resolve, reject) => {
            const transaction = database.transaction(registrationStore, "readwrite");
            transaction.objectStore(registrationStore).clear();
            transaction.oncomplete = () => resolve();
            transaction.onerror = () => reject(transaction.error);
            transaction.onabort = () => reject(transaction.error);
        });
    };

    const updateQueueCount = async () => {
        if (!offlineEnabled) {
            return [];
        }
        const items = await readQueue();
        if (pendingCount) {
            pendingCount.textContent = String(items.length);
        }
        return items;
    };

    const renderQueue = async () => {
        if (!offlineEnabled) {
            return;
        }

        const items = await updateQueueCount();
        if (!queueList) {
            return;
        }
        queueList.replaceChildren();
        if (items.length === 0) {
            const empty = document.createElement("div");
            empty.className = "empty-state";
            empty.textContent = "No hay registros pendientes de sincronización.";
            queueList.append(empty);
            return;
        }

        for (const item of items) {
            const card = document.createElement("article");
            card.className = "offline-queue-item";
            const details = document.createElement("div");
            const title = document.createElement("h2");
            title.textContent = `${item.fields.nombres} ${item.fields.apellidos}`;
            const info = document.createElement("p");
            info.textContent = `DNI ${item.fields.dni} · Comité ${item.fields.comiteId}`;
            const status = document.createElement("span");
            status.className = "offline-queue-status";
            status.textContent = item.status === "review"
                ? "Requiere revisión"
                : "Pendiente de sincronizar";
            details.append(title, info, status);
            if (item.lastError) {
                const error = document.createElement("p");
                error.textContent = item.lastError;
                details.append(error);
            }

            const discard = document.createElement("button");
            discard.type = "button";
            discard.className = "btn btn-quiet btn-sm";
            discard.textContent = "Descartar";
            discard.addEventListener("click", async () => {
                await removeQueueItem(item.localId);
                await renderQueue();
            });
            card.append(details, discard);
            queueList.append(card);
        }
    };

    const syncQueue = async () => {
        if (!offlineEnabled || syncInProgress || !navigator.onLine) {
            return;
        }
        syncInProgress = true;
        if (syncNowButton) {
            syncNowButton.disabled = true;
        }
        try {
            const items = (await readQueue())
                .filter((item) => item.status === "pending")
                .slice(0, 50);
            let completed = 0;
            for (const item of items) {
                let response;
                try {
                    response = await fetch("/api/beneficiarios", {
                        method: "POST",
                        credentials: "same-origin",
                        redirect: "error",
                        headers: {
                            "Content-Type": "application/json",
                            "Accept": "application/json",
                            "Idempotency-Key": item.localId
                        },
                        body: JSON.stringify(item.fields)
                    });
                } catch {
                    item.attempts++;
                    item.lastError = "Sin conexión con el servidor.";
                    await saveQueueItem(item);
                    notify("#offline-sync-error", item.lastError, true);
                    break;
                }

                if (response.status === 201 || response.status === 200) {
                    await removeQueueItem(item.localId);
                    completed++;
                    continue;
                }
                if (response.status === 401) {
                    item.attempts++;
                    item.lastError = "La sesión expiró.";
                    await saveQueueItem(item);
                    showLoginPrompt();
                    break;
                }
                if (response.status === 409) {
                    item.status = "review";
                    item.lastError = "El DNI ya está registrado. Requiere revisión.";
                    await saveQueueItem(item);
                    continue;
                }

                if (response.status >= 500) {
                    item.attempts++;
                    item.lastError = `Error del servidor (${response.status}).`;
                    await saveQueueItem(item);
                    notify("#offline-sync-error", item.lastError, true);
                    break;
                }

                item.status = "review";
                item.lastError = `El servidor rechazó el registro (${response.status}).`;
                await saveQueueItem(item);
            }

            if (completed > 0) {
                notify("#offline-sync-message", `${completed} registro(s) sincronizado(s).`);
            }
            await renderQueue();
        } catch (error) {
            console.error("No se pudo sincronizar la cola offline.", error);
            notify("#offline-sync-error", "No se pudo leer la cola offline.", true);
        } finally {
            syncInProgress = false;
            if (syncNowButton) {
                syncNowButton.disabled = false;
            }
        }
    };

    const payloadFromForm = () => ({
        dni: registrationForm.elements.namedItem("Beneficiario.Dni").value.trim(),
        nombres: registrationForm.elements.namedItem("Beneficiario.Nombres").value.trim(),
        apellidos: registrationForm.elements.namedItem("Beneficiario.Apellidos").value.trim(),
        direccion: registrationForm.elements.namedItem("Beneficiario.Direccion").value.trim() || null,
        comiteId: Number.parseInt(
            registrationForm.elements.namedItem("Beneficiario.ComiteId").value,
            10)
    });

    const queueRegistration = async (localId, fields) => {
        await saveQueueItem({
            localId,
            fields,
            status: "pending",
            attempts: 0,
            createdAt: new Date().toISOString(),
            lastError: null
        });
        await updateQueueCount();
    };

    const submitRegistration = async (event) => {
        event.preventDefault();
        if (registrationForm.dataset.submitting === "true"
            || !registrationForm.reportValidity()
            || (window.jQuery
                && typeof window.jQuery.fn.valid === "function"
                && !window.jQuery(registrationForm).valid())) {
            return;
        }

        registrationForm.dataset.submitting = "true";
        const submitButton = registrationForm.querySelector('button[type="submit"]');
        if (submitButton) {
            submitButton.disabled = true;
        }
        const fields = payloadFromForm();
        const localId = crearIdLocal();
        try {
            if (!navigator.onLine) {
                await queueRegistration(localId, fields);
                notify("#offline-registration-message", "Guardado sin conexión.");
                registrationForm.reset();
                return;
            }

            let response;
            try {
                response = await fetch("/api/beneficiarios", {
                    method: "POST",
                    credentials: "same-origin",
                    redirect: "error",
                    headers: {
                        "Content-Type": "application/json",
                        "Accept": "application/json",
                        "Idempotency-Key": localId
                    },
                    body: JSON.stringify(fields)
                });
            } catch {
                await queueRegistration(localId, fields);
                notify("#offline-registration-message", "Guardado sin conexión.");
                registrationForm.reset();
                return;
            }

            if (response.status === 201 || response.status === 200) {
                window.location.assign("/Beneficiarios");
                return;
            }
            if (response.status === 401) {
                showLoginPrompt();
                return;
            }
            if (response.status === 409) {
                notify(
                    "#offline-registration-error",
                    "El DNI ya tiene una inscripción activa. Revise los datos.",
                    true);
                return;
            }
            notify(
                "#offline-registration-error",
                `No se pudo guardar el registro (respuesta ${response.status}).`,
                true);
        } catch (error) {
            console.error("No se pudo guardar el registro offline.", error);
            notify("#offline-registration-error", "No se pudo guardar el registro.", true);
        } finally {
            registrationForm.dataset.submitting = "false";
            if (submitButton) {
                submitButton.disabled = false;
            }
        }
    };

    const clearDynamicCache = async (registration) => {
        if (!("serviceWorker" in navigator)) {
            return;
        }
        const worker = navigator.serviceWorker.controller
            || registration?.active
            || serviceWorkerRegistration?.active;
        if (!worker) {
            return;
        }
        await new Promise((resolve) => {
            const channel = new MessageChannel();
            const timeout = window.setTimeout(resolve, 750);
            channel.port1.onmessage = () => {
                window.clearTimeout(timeout);
                channel.port1.close();
                resolve();
            };
            worker.postMessage({ type: "CLEAR_PRIVATE_CACHE" }, [channel.port2]);
        });
    };

    const bindLogoutForms = () => {
        document.querySelectorAll("[data-offline-logout]").forEach((form) => {
            form.addEventListener("submit", async (event) => {
                if (form.dataset.offlineLogout === "true") {
                    return;
                }
                event.preventDefault();
                form.dataset.offlineLogout = "true";
                try {
                    await clearQueue();
                } catch (error) {
                    console.error("No se pudo limpiar la cola offline al cerrar sesión.", error);
                }
                try {
                    await clearDynamicCache(serviceWorkerRegistration);
                } catch (error) {
                    console.error("No se pudo limpiar la caché al cerrar sesión.", error);
                }
                form.submit();
            });
        });
    };

    const initialize = async () => {
        updateConnectionStatus();
        window.addEventListener("online", updateConnectionStatus);
        window.addEventListener("offline", updateConnectionStatus);

        if (isIosSafari()) {
            if (iosHint && !window.navigator.standalone) {
                iosHint.classList.remove("d-none");
            }
            if (iosRegistrationHint) {
                iosRegistrationHint.hidden = false;
            }
        }
        bindLogoutForms();

        window.addEventListener("beforeinstallprompt", (event) => {
            event.preventDefault();
            deferredInstallPrompt = event;
            if (installButton) {
                installButton.hidden = false;
            }
        });
        installButton?.addEventListener("click", async () => {
            if (!deferredInstallPrompt) {
                return;
            }
            await deferredInstallPrompt.prompt();
            deferredInstallPrompt = null;
            installButton.hidden = true;
        });

        if (!("serviceWorker" in navigator)) {
            return;
        }

        try {
            serviceWorkerRegistration = await navigator.serviceWorker.register(
                "/sw.js",
                { scope: "/" });
            serviceWorkerRegistration.update().catch((error) =>
                console.warn("No se pudo comprobar una actualización PWA.", error));
            if (pendingLink && navigator.onLine) {
                navigator.serviceWorker.ready.then((readyRegistration) => {
                    readyRegistration.active?.postMessage({ type: "CACHE_CREATE_FORM" });
                }).catch((error) =>
                    console.warn("No se pudo precargar el formulario offline.", error));
            }
        } catch (error) {
            console.warn("No se pudo registrar el service worker; modo offline desactivado.", error);
            return;
        }

        if (!("indexedDB" in window)) {
            return;
        }
        try {
            await openDatabase();
            offlineEnabled = true;
        } catch (error) {
            console.warn("No se pudo abrir IndexedDB; modo offline desactivado.", error);
            return;
        }

        if (pendingLink) {
            pendingLink.hidden = false;
        }
        if (syncNowButton) {
            syncNowButton.hidden = false;
            syncNowButton.addEventListener("click", syncQueue);
        }
        registrationForm?.addEventListener("submit", submitRegistration);
        await updateQueueCount();
        await renderQueue();
        syncQueue();
        window.addEventListener("online", syncQueue);
        document.addEventListener("visibilitychange", () => {
            if (document.visibilityState === "visible") {
                syncQueue();
            }
        });

    };

    initialize().catch((error) => {
        console.error("No se pudo inicializar el modo offline.", error);
    });
})();

(() => {
    const primaryTouchPointer = window.matchMedia("(pointer: coarse) and (hover: none)");
    const hasTouchScreen = navigator.maxTouchPoints > 0
        || ("ontouchstart" in window && primaryTouchPointer.matches);
    const isTouchFirstDevice = () => hasTouchScreen && primaryTouchPointer.matches;

    const readPosition = (storageKey) => {
        let serialized;
        try {
            serialized = window.localStorage.getItem(storageKey);
        } catch (error) {
            console.warn("No se pudo leer la posición de la burbuja.", error);
            return null;
        }

        if (!serialized) {
            return null;
        }

        let position;
        try {
            position = JSON.parse(serialized);
        } catch (error) {
            console.warn("La posición guardada de la burbuja no es válida.", error);
            return null;
        }

        if (!position
            || typeof position !== "object"
            || !Number.isFinite(position.left)
            || !Number.isFinite(position.top)) {
            console.warn("La posición guardada de la burbuja no contiene coordenadas válidas.");
            return null;
        }
        return position;
    };

    const registerMovableBubble = (element, storageKey) => {
        if (!element || element.dataset.movableReady === "true") {
            return;
        }

        const state = {
            left: 0,
            top: 0,
            pointerId: null,
            captureTarget: null,
            startX: 0,
            startY: 0,
            originLeft: 0,
            originTop: 0,
            dragging: false,
            suppressPointerClick: false,
            clickSuppressionTimer: null,
            enabled: false,
            addedAriaDescription: false
        };
        element.dataset.movableReady = "true";

        const focusTarget = element.matches("a, button, [tabindex]")
            ? element
            : element.querySelector("a, button, [tabindex]");

        const savePosition = () => {
            try {
                window.localStorage.setItem(
                    storageKey,
                    JSON.stringify({ left: state.left, top: state.top }));
            } catch (error) {
                console.warn("No se pudo guardar la posición de la burbuja.", error);
            }
        };

        const applyPosition = (left, top) => {
            const maxLeft = Math.max(0, window.innerWidth - element.offsetWidth);
            const maxTop = Math.max(0, window.innerHeight - element.offsetHeight);
            state.left = Math.min(Math.max(0, left), maxLeft);
            state.top = Math.min(Math.max(0, top), maxTop);
            element.style.position = "fixed";
            element.style.left = `${state.left}px`;
            element.style.top = `${state.top}px`;
            element.style.right = "auto";
            element.style.bottom = "auto";
            if (element.id === "chatbot-bubble") {
                element.dataset.labelSide = state.left < 140 ? "left" : "right";
            }
        };

        const handlePointerDown = (event) => {
            if (state.pointerId === null) {
                state.suppressPointerClick = false;
                window.clearTimeout(state.clickSuppressionTimer);
            }
            if (event.pointerType !== "touch"
                || event.isPrimary === false
                || event.button !== 0) {
                return;
            }

            state.pointerId = event.pointerId;
            state.startX = event.clientX;
            state.startY = event.clientY;
            state.originLeft = state.left;
            state.originTop = state.top;
            state.captureTarget = event.target instanceof Element
                ? event.target
                : element;
            state.dragging = false;
            if (typeof state.captureTarget.setPointerCapture === "function") {
                state.captureTarget.setPointerCapture(event.pointerId);
            }
        };

        const handlePointerMove = (event) => {
            if (event.pointerId !== state.pointerId) {
                return;
            }

            const deltaX = event.clientX - state.startX;
            const deltaY = event.clientY - state.startY;
            if (!state.dragging && Math.hypot(deltaX, deltaY) >= 6) {
                state.dragging = true;
                element.classList.add("is-dragging");
            }
            if (state.dragging) {
                event.preventDefault();
                applyPosition(state.originLeft + deltaX, state.originTop + deltaY);
            }
        };

        const finishPointer = (event, canceled) => {
            if (event.pointerId !== state.pointerId) {
                return;
            }

            if (state.dragging) {
                savePosition();
                element.classList.remove("is-dragging");
                if (!canceled) {
                    state.suppressPointerClick = true;
                    window.clearTimeout(state.clickSuppressionTimer);
                    state.clickSuppressionTimer = window.setTimeout(() => {
                        state.suppressPointerClick = false;
                    }, 400);
                }
            }
            state.pointerId = null;
            state.captureTarget = null;
            state.dragging = false;
        };

        const handlePointerUp = (event) => finishPointer(event, false);
        const handlePointerCancel = (event) => finishPointer(event, true);
        const handleClick = (event) => {
            if (!state.suppressPointerClick || event.detail === 0) {
                return;
            }
            state.suppressPointerClick = false;
            window.clearTimeout(state.clickSuppressionTimer);
            event.preventDefault();
            event.stopPropagation();
        };

        const clampToViewport = () => {
            const previousLeft = state.left;
            const previousTop = state.top;
            applyPosition(state.left, state.top);
            if (state.left !== previousLeft || state.top !== previousTop) {
                savePosition();
            }
        };

        const enableDragging = () => {
            if (state.enabled) {
                return;
            }

            const initialRect = element.getBoundingClientRect();
            state.left = initialRect.left;
            state.top = initialRect.top;
            state.enabled = true;
            element.classList.add("is-movable");

            if (focusTarget && !focusTarget.hasAttribute("aria-description")) {
                focusTarget.setAttribute(
                    "aria-description",
                    "Arrastre con un dedo para mover este control.");
                state.addedAriaDescription = true;
            }

            const savedPosition = readPosition(storageKey);
            applyPosition(
                savedPosition ? savedPosition.left : initialRect.left,
                savedPosition ? savedPosition.top : initialRect.top);

            element.addEventListener("pointerdown", handlePointerDown);
            element.addEventListener("pointermove", handlePointerMove, { passive: false });
            element.addEventListener("pointerup", handlePointerUp);
            element.addEventListener("pointercancel", handlePointerCancel);
            element.addEventListener("click", handleClick, true);
            window.addEventListener("resize", clampToViewport, { passive: true });
            window.addEventListener("orientationchange", clampToViewport, { passive: true });
        };

        const disableDragging = () => {
            if (!state.enabled) {
                return;
            }

            if (state.pointerId !== null
                && state.captureTarget
                && typeof state.captureTarget.hasPointerCapture === "function"
                && state.captureTarget.hasPointerCapture(state.pointerId)) {
                state.captureTarget.releasePointerCapture(state.pointerId);
            }

            element.removeEventListener("pointerdown", handlePointerDown);
            element.removeEventListener("pointermove", handlePointerMove);
            element.removeEventListener("pointerup", handlePointerUp);
            element.removeEventListener("pointercancel", handlePointerCancel);
            element.removeEventListener("click", handleClick, true);
            window.removeEventListener("resize", clampToViewport);
            window.removeEventListener("orientationchange", clampToViewport);
            window.clearTimeout(state.clickSuppressionTimer);
            state.pointerId = null;
            state.captureTarget = null;
            state.dragging = false;
            state.suppressPointerClick = false;
            state.enabled = false;

            element.classList.remove("is-movable", "is-dragging");
            element.style.removeProperty("position");
            element.style.removeProperty("left");
            element.style.removeProperty("right");
            element.style.removeProperty("top");
            element.style.removeProperty("bottom");
            delete element.dataset.labelSide;
            if (state.addedAriaDescription) {
                focusTarget?.removeAttribute("aria-description");
                state.addedAriaDescription = false;
            }
        };

        const updateDraggingMode = () => {
            if (isTouchFirstDevice()) {
                enableDragging();
            } else {
                disableDragging();
            }
        };

        if (typeof primaryTouchPointer.addEventListener === "function") {
            primaryTouchPointer.addEventListener("change", updateDraggingMode);
        } else {
            primaryTouchPointer.addListener(updateDraggingMode);
        }
        updateDraggingMode();
    };

    window.registerProgramSocialMovableBubble = registerMovableBubble;
    document.querySelectorAll(".beneficiary-fab").forEach((bubble) => {
        registerMovableBubble(bubble, "program-social-beneficiary-fab-position");
    });
})();
