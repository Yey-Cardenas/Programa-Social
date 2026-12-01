using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto.Controllers;
using Proyecto.Data;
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
        var controller = new HomeController(context, reportes)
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
}
