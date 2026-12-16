/**
 * Chatbot flotante — Portal del Ciudadano
 * Arquitectura: motor de respuestas local + API /api/portal/chatbot/mensaje
 * Primera etapa: respuestas controladas (sin dependencia de IA externa).
 */
(function () {
    'use strict';

    // ── Constantes ────────────────────────────────────────────────────────────
    const FAQ = [
        '¿Cómo me inscribo?',
        '¿Qué documentos necesito?',
        '¿Cómo consulto mi solicitud?',
        '¿Cómo subsano una observación?',
        '¿Cómo funciona la revalidación?',
        '¿Dónde puedo ser atendido?',
        '¿Cómo sé si fui aprobado?',
        '¿Cómo consulto mis notificaciones?',
    ];

    const WELCOME = '¡Hola! Soy el asistente virtual del Portal de Programas Sociales de la Municipalidad Provincial de Huamanga. ¿En qué te puedo ayudar hoy?';

    // ── Estado ────────────────────────────────────────────────────────────────
    let conversacion = [];
    let abierto = false;
    let enviando = false;

    // ── Obtener token antiforgery ──────────────────────────────────────────────
    function getToken() {
        return document.querySelector('input[name="__RequestVerificationToken"]')?.value
            || document.querySelector('meta[name="RequestVerificationToken"]')?.getAttribute('content')
            || '';
    }

    // ── Crear DOM ──────────────────────────────────────────────────────────────
    function init() {
        if (document.getElementById('chatbot-bubble')) return; // ya montado

        // Burbuja
        const bubble = document.createElement('div');
        bubble.id = 'chatbot-bubble';
        bubble.innerHTML = `
            <span id="chatbot-label">¿Necesitas ayuda?</span>
            <button id="chatbot-btn" aria-label="Abrir asistente virtual" title="Asistente virtual">
                <svg class="robot-icon" xmlns="http://www.w3.org/2000/svg" width="28" height="28" viewBox="0 0 64 64" aria-hidden="true" style="display:block;overflow:visible">
                    <!-- Antena -->
                    <line x1="32" y1="4" x2="32" y2="14" stroke="white" stroke-width="3" stroke-linecap="round"/>
                    <circle cx="32" cy="4" r="3" fill="white"/>
                    <!-- Cabeza -->
                    <rect x="12" y="14" width="40" height="28" rx="8" ry="8" fill="white"/>
                    <!-- Ojos -->
                    <circle cx="23" cy="26" r="4.5" fill="#0B2F5B"/>
                    <circle cx="41" cy="26" r="4.5" fill="#0B2F5B"/>
                    <!-- Brillo ojos -->
                    <circle cx="25" cy="24" r="1.4" fill="white"/>
                    <circle cx="43" cy="24" r="1.4" fill="white"/>
                    <!-- Boca sonriente -->
                    <path d="M22 35 Q32 42 42 35" stroke="#0B2F5B" stroke-width="2.5" fill="none" stroke-linecap="round"/>
                    <!-- Cuerpo -->
                    <rect x="19" y="44" width="26" height="14" rx="5" ry="5" fill="rgba(255,255,255,0.85)"/>
                    <!-- Brazos -->
                    <rect x="7" y="45" width="10" height="7" rx="3.5" fill="rgba(255,255,255,0.75)"/>
                    <rect x="47" y="45" width="10" height="7" rx="3.5" fill="rgba(255,255,255,0.75)"/>
                </svg>
                <span id="chatbot-badge"></span>
            </button>`;
        document.body.appendChild(bubble);
        if (typeof window.registerProgramSocialMovableBubble === 'function') {
            window.registerProgramSocialMovableBubble(
                bubble,
                'program-social-chatbot-position');
        }

        // Ventana
        const win = document.createElement('div');
        win.id = 'chatbot-window';
        win.setAttribute('role', 'dialog');
        win.setAttribute('aria-label', 'Asistente virtual');
        win.innerHTML = `
            <div id="chatbot-header">
                <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" fill="currentColor" viewBox="0 0 16 16">
                    <path d="M6 12.5a.5.5 0 0 1 .5-.5h3a.5.5 0 0 1 0 1h-3a.5.5 0 0 1-.5-.5M3 8.062C3 6.76 4.235 5.765 5.53 5.886a26.6 26.6 0 0 0 4.94 0C11.765 5.765 13 6.76 13 8.062v1.157a.93.93 0 0 1-.765.935c-.845.147-2.34.346-4.235.346s-3.39-.2-4.235-.346A.93.93 0 0 1 3 9.219zm4.542-.827a.25.25 0 0 0-.217.065l-.868.886-.769-.866A.25.25 0 0 0 5.4 7.5H4.5a.5.5 0 0 0 0 1h.886l.994 1.12a.25.25 0 0 0 .36.012L8 8.52l.26.3A.25.25 0 0 0 8.75 9h.5a.5.5 0 0 0 0-1h-.428L7.746 7.1a.25.25 0 0 0-.204-.065"/>
                    <path d="M9.796 1.343c-.527-1.79-3.065-1.79-3.592 0l-.094.319a.873.873 0 0 1-1.255.52l-.292-.16c-1.64-.892-3.433.902-2.54 2.541l.159.292a.873.873 0 0 1-.52 1.255l-.319.094c-1.79.527-1.79 3.065 0 3.592l.319.094a.873.873 0 0 1 .52 1.255l-.16.292c-.892 1.64.901 3.434 2.541 2.54l.292-.159a.873.873 0 0 1 1.255.52l.094.319c.527 1.79 3.065 1.79 3.592 0l.094-.319a.873.873 0 0 1 1.255-.52l.292.16c1.64.893 3.434-.902 2.54-2.541l-.159-.292a.873.873 0 0 1 .52-1.255l.319-.094c1.79-.527 1.79-3.065 0-3.592l-.319-.094a.873.873 0 0 1-.52-1.255l.16-.292c.893-1.64-.902-3.433-2.541-2.54l-.292.159a.873.873 0 0 1-1.255-.52zm-2.633.283c.246-.835 1.428-.835 1.674 0l.094.319a1.873 1.873 0 0 0 2.693 1.115l.291-.16c.764-.415 1.6.42 1.184 1.185l-.159.292a1.873 1.873 0 0 0 1.116 2.692l.318.094c.835.246.835 1.428 0 1.674l-.319.094a1.873 1.873 0 0 0-1.115 2.693l.16.291c.415.764-.42 1.6-1.185 1.184l-.291-.159a1.873 1.873 0 0 0-2.693 1.116l-.094.318c-.246.835-1.428.835-1.674 0l-.094-.319a1.873 1.873 0 0 0-2.692-1.115l-.292.16c-.764.415-1.6-.42-1.184-1.185l.159-.291A1.873 1.873 0 0 0 1.945 8.93l-.319-.094c-.835-.246-.835-1.428 0-1.674l.319-.094A1.873 1.873 0 0 0 3.06 4.377l-.16-.292c-.415-.764.42-1.6 1.185-1.184l.292.159a1.873 1.873 0 0 0 2.692-1.115z"/>
                </svg>
                <span class="chatbot-title">Asistente Virtual – Programa Social</span>
                <button id="chatbot-min"  title="Minimizar" aria-label="Minimizar">
                    <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" fill="currentColor" viewBox="0 0 16 16"><path d="M2 8a.5.5 0 0 1 .5-.5h11a.5.5 0 0 1 0 1h-11A.5.5 0 0 1 2 8"/></svg>
                </button>
                <button id="chatbot-close" title="Cerrar" aria-label="Cerrar">
                    <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" fill="currentColor" viewBox="0 0 16 16"><path d="M4.646 4.646a.5.5 0 0 1 .708 0L8 7.293l2.646-2.647a.5.5 0 0 1 .708.708L8.707 8l2.647 2.646a.5.5 0 0 1-.708.708L8 8.707l-2.646 2.647a.5.5 0 0 1-.708-.708L7.293 8 4.646 5.354a.5.5 0 0 1 0-.708"/></svg>
                </button>
            </div>
            <div id="chatbot-messages"></div>
            <div id="chatbot-faq"></div>
            <div id="chatbot-input-area">
                <input id="chatbot-input" type="text" placeholder="Escribe tu pregunta…" autocomplete="off" maxlength="300" />
                <button id="chatbot-send" aria-label="Enviar mensaje">
                    <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" fill="currentColor" viewBox="0 0 16 16"><path d="M15.964.686a.5.5 0 0 0-.65-.65L.767 5.855H.766l-.452.18a.5.5 0 0 0-.082.887l.41.26.001.002 4.995 3.178 1.59 2.498C8 14 8 13 8 12.5a4.5 4.5 0 0 1 5.965-4.22z"/><path d="M15.808 5.998 8.5 14.5l1.342-2.316A4.5 4.5 0 0 1 15.808 5.998"/></svg>
                </button>
            </div>`;
        document.body.appendChild(win);

        // ── Eventos ────────────────────────────────────────────────────────────
        document.getElementById('chatbot-btn').addEventListener('click', toggleChat);
        document.getElementById('chatbot-close').addEventListener('click', cerrar);
        document.getElementById('chatbot-min').addEventListener('click', cerrar);
        document.getElementById('chatbot-send').addEventListener('click', enviarMensaje);
        document.getElementById('chatbot-input').addEventListener('keydown', e => {
            if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); enviarMensaje(); }
        });

        // FAQ chips
        const faqEl = document.getElementById('chatbot-faq');
        FAQ.forEach(q => {
            const chip = document.createElement('button');
            chip.className = 'faq-chip';
            chip.textContent = q;
            chip.addEventListener('click', () => enviarDesdeChip(q));
            faqEl.appendChild(chip);
        });

        // Mensaje de bienvenida en memoria (no lo enviamos todavía)
        conversacion.push({ rol: 'bot', texto: WELCOME });

        // Ocultar etiqueta tras animación
        setTimeout(() => {
            const lbl = document.getElementById('chatbot-label');
            if (lbl) lbl.style.display = 'none';
        }, 4200);

        // Contador de notificaciones
        actualizarConteoNotificaciones();
        setInterval(actualizarConteoNotificaciones, 60_000);
    }

    // ── Abrir / cerrar ────────────────────────────────────────────────────────
    function toggleChat() {
        if (abierto) { cerrar(); } else { abrir(); }
    }

    function abrir() {
        if (abierto) return;
        abierto = true;
        const win = document.getElementById('chatbot-window');
        win.classList.add('open');
        renderMensajes();
        document.getElementById('chatbot-input').focus();
    }

    function cerrar() {
        abierto = false;
        document.getElementById('chatbot-window').classList.remove('open');
    }

    // ── Render mensajes ───────────────────────────────────────────────────────
    function renderMensajes() {
        const contenedor = document.getElementById('chatbot-messages');
        contenedor.innerHTML = '';
        conversacion.forEach(m => agregarBurbuja(m.rol, m.texto, false));
        contenedor.scrollTop = contenedor.scrollHeight;
    }

    function agregarBurbuja(rol, texto, scroll = true) {
        const contenedor = document.getElementById('chatbot-messages');
        const div = document.createElement('div');
        div.className = `chat-msg chat-msg--${rol}`;
        // Parseo básico: **negrita** → <strong>
        div.innerHTML = texto
            .replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>')
            .replace(/\n/g, '<br>');
        contenedor.appendChild(div);
        if (scroll) contenedor.scrollTop = contenedor.scrollHeight;
        return div;
    }

    // ── Envío ─────────────────────────────────────────────────────────────────
    function enviarDesdeChip(pregunta) {
        if (enviando) return;
        document.getElementById('chatbot-input').value = pregunta;
        abrir();
        enviarMensaje();
    }

    async function enviarMensaje() {
        if (enviando) return;
        const input = document.getElementById('chatbot-input');
        const texto = input.value.trim();
        if (!texto) return;

        input.value = '';
        conversacion.push({ rol: 'user', texto });
        agregarBurbuja('user', texto);

        enviando = true;
        const sendBtn = document.getElementById('chatbot-send');
        sendBtn.disabled = true;

        const typingDiv = agregarBurbuja('typing', 'Escribiendo…');

        try {
            const token = getToken();
            const resp = await fetch('/api/portal/chatbot/mensaje', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': token
                },
                body: JSON.stringify({ mensaje: texto })
            });

            typingDiv.remove();

            if (resp.ok) {
                const data = await resp.json();
                conversacion.push({ rol: 'bot', texto: data.respuesta });
                agregarBurbuja('bot', data.respuesta);
            } else {
                const fallback = 'Ocurrió un problema al procesar tu consulta. Por favor, inténtalo de nuevo.';
                conversacion.push({ rol: 'bot', texto: fallback });
                agregarBurbuja('bot', fallback);
            }
        } catch {
            typingDiv.remove();
            const fallback = 'No se pudo conectar con el asistente. Verifica tu conexión e inténtalo de nuevo.';
            conversacion.push({ rol: 'bot', texto: fallback });
            agregarBurbuja('bot', fallback);
        } finally {
            enviando = false;
            sendBtn.disabled = false;
            input.focus();
        }
    }

    // ── Contador de notificaciones ────────────────────────────────────────────
    async function actualizarConteoNotificaciones() {
        try {
            const r = await fetch('/api/portal/notificaciones/conteo');
            if (!r.ok) return;
            const d = await r.json();
            const badge = document.getElementById('chatbot-badge');
            if (!badge) return;
            if (d.conteo > 0) {
                badge.textContent = d.conteo > 9 ? '9+' : d.conteo;
                badge.style.display = 'flex';
            } else {
                badge.style.display = 'none';
            }
            // también actualizar icono en el layout si existe
            const layoutBadge = document.getElementById('notif-conteo-badge');
            if (layoutBadge) layoutBadge.textContent = d.conteo > 0 ? d.conteo : '';
        } catch { /* silencioso */ }
    }

    // ── Inicializar cuando el DOM esté listo ──────────────────────────────────
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
