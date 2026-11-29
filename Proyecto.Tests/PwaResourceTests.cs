using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Proyecto.Shared;
using Xunit;

namespace Proyecto.Tests;

public sealed class PwaResourceTests
{
    [Fact]
    public async Task PwaResourcesAreServedWithTheirExpectedContentTypes()
    {
        var webRoot = FindWebRoot();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(webRoot),
            ContentTypeProvider = PwaStaticFiles.CreateContentTypeProvider()
        });

        await app.StartAsync();
        try
        {
            var server = app.Services.GetRequiredService<IServer>();
            var address = server.Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            using var client = new HttpClient { BaseAddress = new Uri(address) };

            await AssertContentTypeAsync(client, "/sw.js", "text/javascript");
            await AssertContentTypeAsync(client, "/manifest.webmanifest", "application/manifest+json");
            await AssertContentTypeAsync(client, "/offline.html", "text/html");
        }
        finally
        {
            await app.StopAsync();
        }
    }

    private static async Task AssertContentTypeAsync(
        HttpClient client,
        string path,
        string expectedContentType)
    {
        using var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        Assert.Equal(expectedContentType, response.Content.Headers.ContentType?.MediaType);
    }

    private static string FindWebRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "Proyecto", "wwwroot");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new DirectoryNotFoundException("No se encontró Proyecto\\wwwroot para las pruebas PWA.");
    }
}
