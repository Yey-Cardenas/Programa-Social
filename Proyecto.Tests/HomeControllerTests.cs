using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Proyecto.Controllers;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Beneficiarios.Models;
using Proyecto.Modules.Reportes.Interfaces;
using Proyecto.Modules.Reportes.Models;
using Xunit;

namespace Proyecto.Tests;

public sealed class HomeControllerTests
{
    [Fact]
    public async Task Index_AnonymousDoesNotCallReportsOrLoadSummaryData()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().Options;
        using var context = new AppDbContext(options);
        var reportes = new TrackingReportesService();
        var controller = new HomeController(context, CrearUserManager(), reportes)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        var result = Assert.IsType<ViewResult>(await controller.Index(CancellationToken.None));
        var modelo = Assert.IsType<ResumenBeneficiariosViewModel>(result.Model);

        Assert.Equal(0, reportes.Llamadas);
        Assert.Null(modelo.TotalActivos);
        Assert.Null(modelo.TotalProgramas);
        Assert.Null(modelo.PorComite);
    }

    private static UserManager<ApplicationUser> CrearUserManager() =>
        new(
            new UnusedUserStore(),
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            [],
            [],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<ApplicationUser>>.Instance);

    private sealed class TrackingReportesService : IReportesService
    {
        public int Llamadas { get; private set; }

        public Task<int> ContarBeneficiariosActivosAsync(CancellationToken cancellationToken = default)
        {
            Llamadas++;
            return Task.FromResult(1);
        }

        public Task<CoberturaReporte> ObtenerCoberturaAsync(
            int? comiteId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new CoberturaReporte([], []));
    }

    private sealed class UnusedUserStore : IUserStore<ApplicationUser>
    {
        public Task<IdentityResult> CreateAsync(
            ApplicationUser user,
            CancellationToken cancellationToken) => throw new InvalidOperationException();

        public Task<IdentityResult> UpdateAsync(
            ApplicationUser user,
            CancellationToken cancellationToken) => throw new InvalidOperationException();

        public Task<IdentityResult> DeleteAsync(
            ApplicationUser user,
            CancellationToken cancellationToken) => throw new InvalidOperationException();

        public Task<string> GetUserIdAsync(
            ApplicationUser user,
            CancellationToken cancellationToken) => throw new InvalidOperationException();

        public Task<string?> GetUserNameAsync(
            ApplicationUser user,
            CancellationToken cancellationToken) => throw new InvalidOperationException();

        public Task SetUserNameAsync(
            ApplicationUser user,
            string? userName,
            CancellationToken cancellationToken) => throw new InvalidOperationException();

        public Task<string?> GetNormalizedUserNameAsync(
            ApplicationUser user,
            CancellationToken cancellationToken) => throw new InvalidOperationException();

        public Task SetNormalizedUserNameAsync(
            ApplicationUser user,
            string? normalizedName,
            CancellationToken cancellationToken) => throw new InvalidOperationException();

        public Task<ApplicationUser?> FindByIdAsync(
            string userId,
            CancellationToken cancellationToken) => throw new InvalidOperationException();

        public Task<ApplicationUser?> FindByNameAsync(
            string normalizedUserName,
            CancellationToken cancellationToken) => throw new InvalidOperationException();

        public void Dispose()
        {
        }
    }
}
