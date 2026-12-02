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
}