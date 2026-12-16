using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace Proyecto.E2ETests;

[Parallelizable(ParallelScope.Self)]
[TestFixture]
public class FlujoBeneficiariosE2ETests : PageTest
{
    private static string BaseUrl =>
        (Environment.GetEnvironmentVariable("E2E_BASE_URL") ?? "http://localhost:5288").TrimEnd('/');

    public override BrowserNewContextOptions ContextOptions() => new()
    {
        IgnoreHTTPSErrors = true
    };

    [Test]
    public async Task FlujoCompleto_CargaInicioYLogin_RespondeCorrectamente()
    {
        // 1. Navegar a la página principal
        await Page.GotoAsync(BaseUrl);
        await Expect(Page).ToHaveTitleAsync(new System.Text.RegularExpressions.Regex(".*"));

        // 2. Ir al login y comprobar que el formulario está visible
        await Page.GotoAsync($"{BaseUrl}/Account/Login");
        await Expect(Page.Locator("button[type='submit']")).ToBeVisibleAsync();
    }

    [Test]
    public async Task BurbujasFlotantes_SoloSeArrastranEnDispositivosTouchFirst()
    {
        var rootPath = Path.GetFullPath(Path.Combine(
            TestContext.CurrentContext.TestDirectory,
            "..",
            "..",
            "..",
            ".."));
        var cssPath = Path.Combine(rootPath, "Proyecto", "wwwroot", "css", "site.css");
        var siteScriptPath = Path.Combine(rootPath, "Proyecto", "wwwroot", "js", "site.js");
        var chatbotScriptPath = Path.Combine(rootPath, "Proyecto", "wwwroot", "js", "chatbot.js");

        await Page.SetContentAsync(
            """
            <!doctype html>
            <html lang="es">
            <head><meta name="viewport" content="width=device-width, initial-scale=1"></head>
            <body>
                <a class="beneficiary-fab" href="#">+</a>
            </body>
            </html>
            """);
        await Page.AddStyleTagAsync(new PageAddStyleTagOptions { Path = cssPath });
        await Page.EvaluateAsync(
            """
            () => {
                Object.defineProperty(navigator, "maxTouchPoints", {
                    configurable: true,
                    value: 5
                });
                const nativeMatchMedia = window.matchMedia.bind(window);
                const listeners = new Set();
                const touchPointer = {
                    matches: false,
                    addEventListener: (_, listener) => listeners.add(listener),
                    addListener: listener => listeners.add(listener)
                };
                window.matchMedia = query => query.includes("(pointer: coarse)")
                    ? touchPointer
                    : nativeMatchMedia(query);
                window.setTouchPointer = matches => {
                    touchPointer.matches = matches;
                    listeners.forEach(listener => listener({ matches }));
                };
                Element.prototype.setPointerCapture = function () {};
            }
            """);
        await Page.AddScriptTagAsync(new PageAddScriptTagOptions { Path = siteScriptPath });
        await Page.AddScriptTagAsync(new PageAddScriptTagOptions { Path = chatbotScriptPath });

        await Expect(Page.Locator("#chatbot-bubble")).ToBeVisibleAsync();
        await Page.Locator("#chatbot-btn").ClickAsync();
        await Expect(Page.Locator("#chatbot-window")).ToHaveClassAsync(
            new System.Text.RegularExpressions.Regex("open"));
        await Page.Locator("#chatbot-close").ClickAsync();

        await Page.EvaluateAsync(
            """
            () => {
                const bubbles = [...document.querySelectorAll(".beneficiary-fab, #chatbot-bubble")];
                if (bubbles.length !== 2 || bubbles.some(bubble =>
                    bubble.classList.contains("is-movable") || bubble.style.cssText)) {
                    throw new Error("Las burbujas deben mantener sus posiciones CSS en escritorio.");
                }
                for (const bubble of bubbles) {
                    const rect = bubble.getBoundingClientRect();
                    for (const [pointerId, pointerType] of [[1, "mouse"], [2, "touch"]]) {
                        bubble.dispatchEvent(new PointerEvent("pointerdown", {
                            bubbles: true, pointerId, pointerType,
                            isPrimary: true, button: 0, clientX: rect.left + 8, clientY: rect.top + 8
                        }));
                        bubble.dispatchEvent(new PointerEvent("pointermove", {
                            bubbles: true, pointerId, pointerType,
                            isPrimary: true, clientX: rect.left + 160, clientY: rect.top + 160
                        }));
                        bubble.dispatchEvent(new PointerEvent("pointerup", {
                            bubbles: true, pointerId, pointerType
                        }));
                    }
                }
                if (bubbles.some(bubble => bubble.style.cssText)) {
                    throw new Error("La entrada de escritorio no debe mover las burbujas.");
                }
            }
            """);

        await Page.SetViewportSizeAsync(1366, 768);
        await Page.EvaluateAsync(
            """
            () => {
                const bubbles = [...document.querySelectorAll(".beneficiary-fab, #chatbot-bubble")];
                if (bubbles.some(bubble =>
                    bubble.classList.contains("is-movable") || bubble.style.cssText)) {
                    throw new Error("Redimensionar escritorio no debe activar ni desplazar las burbujas.");
                }
                const [beneficiary, chatbot] = bubbles.map(bubble => getComputedStyle(bubble));
                if (beneficiary.right !== "32px" || beneficiary.bottom !== "56px"
                    || chatbot.right !== "24px" || chatbot.bottom !== "24px") {
                    throw new Error("Las burbujas deben conservar sus coordenadas CSS originales en escritorio.");
                }
            }
            """);

        await Page.EvaluateAsync("() => window.setTouchPointer(true)");
        await Page.EvaluateAsync(
            """
            () => {
                const bubbles = [...document.querySelectorAll(".beneficiary-fab, #chatbot-bubble")];
                if (bubbles.some(bubble => !bubble.classList.contains("is-movable"))) {
                    throw new Error("La tablet debe habilitar el arrastre táctil de ambas burbujas.");
                }
                for (const bubble of bubbles) {
                    const rect = bubble.getBoundingClientRect();
                    bubble.dispatchEvent(new PointerEvent("pointerdown", {
                        bubbles: true, pointerId: 2, pointerType: "touch",
                        isPrimary: true, button: 0, clientX: rect.left + 8, clientY: rect.top + 8
                    }));
                    bubble.dispatchEvent(new PointerEvent("pointermove", {
                        bubbles: true, pointerId: 2, pointerType: "touch",
                        isPrimary: true, clientX: rect.left + 3000, clientY: rect.top + 3000
                    }));
                    bubble.dispatchEvent(new PointerEvent("pointerup", {
                        bubbles: true, pointerId: 2, pointerType: "touch"
                    }));
                    const moved = bubble.getBoundingClientRect();
                    if (Math.abs(moved.right - innerWidth) > 1
                        || Math.abs(moved.bottom - innerHeight) > 1
                        || getComputedStyle(bubble).touchAction !== "none") {
                        throw new Error("El arrastre de tablet debe respetar los límites visibles.");
                    }
                }
            }
            """);

        await Page.SetViewportSizeAsync(390, 844);
        await Page.EvaluateAsync(
            """
            () => {
                for (const bubble of document.querySelectorAll(".beneficiary-fab, #chatbot-bubble")) {
                    const rect = bubble.getBoundingClientRect();
                    bubble.dispatchEvent(new PointerEvent("pointerdown", {
                        bubbles: true, pointerId: 3, pointerType: "touch",
                        isPrimary: true, button: 0, clientX: rect.left + 8, clientY: rect.top + 8
                    }));
                    bubble.dispatchEvent(new PointerEvent("pointermove", {
                        bubbles: true, pointerId: 3, pointerType: "touch",
                        isPrimary: true, clientX: rect.left - 3000, clientY: rect.top - 3000
                    }));
                    bubble.dispatchEvent(new PointerEvent("pointerup", {
                        bubbles: true, pointerId: 3, pointerType: "touch"
                    }));
                    const moved = bubble.getBoundingClientRect();
                    if (moved.left !== 0 || moved.top !== 0
                        || moved.width !== rect.width || moved.height !== rect.height) {
                        throw new Error("El arrastre móvil debe limitarse a la pantalla sin deformar la burbuja.");
                    }
                }
            }
            """);

        await Page.EvaluateAsync("() => window.setTouchPointer(false)");
        await Page.EvaluateAsync(
            """
            () => {
                if ([...document.querySelectorAll(".beneficiary-fab, #chatbot-bubble")]
                    .some(bubble => bubble.classList.contains("is-movable") || bubble.style.cssText)) {
                    throw new Error("Al volver a entrada de escritorio deben restaurarse las posiciones CSS.");
                }
            }
            """);
    }
}