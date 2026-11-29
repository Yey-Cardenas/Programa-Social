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
