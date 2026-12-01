using System.Collections.Concurrent;
using System.Data.Common;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Proyecto.Controllers;
using Proyecto.Data;
using Proyecto.Data.Interfaces;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Beneficiarios.Models;
using Proyecto.Modules.Beneficiarios.Services;
using Proyecto.Shared.Auditoria;
using Xunit;

namespace Proyecto.Tests;

public sealed class BeneficiariosApiTests : IAsyncLifetime
{
    private readonly string _connectionString =
        $"Server=(localdb)\\MSSQLLocalDB;Database=BeneficiariosApiTests_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True";
    private readonly SqlCommandCounter _commandCounter = new();
    private AppDbContext _context = null!;

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_connectionString)
            .AddInterceptors(_commandCounter)
            .Options;
        _context = new AppDbContext(options);
        await _context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    [Fact]
    public async Task List_ReturnsPageAndVisibleTotalCount()
    {
        var comiteId = await CrearComiteAsync();
        await AgregarBeneficiariosAsync(comiteId, 10);
        _context.ChangeTracker.Clear();

        var (beneficiarios, total, controller) =
            await ConsultarListaAsync(PrincipalPersonal(), pagina: 2, tamano: 3);

        Assert.Equal(3, beneficiarios.Count);
        Assert.Equal(10, total);
        Assert.Equal(4, beneficiarios[0].Id);
        Assert.Equal(6, beneficiarios[^1].Id);
        Assert.Equal("10", controller.HttpContext.Response.Headers["X-Total-Count"]);
    }

    [Fact]
    public async Task List_LimitsPageSizeToTwoHundred()
    {
        var comiteId = await CrearComiteAsync();
        await AgregarBeneficiariosAsync(comiteId, 205);
        _context.ChangeTracker.Clear();

        var (beneficiarios, total, controller) =
            await ConsultarListaAsync(PrincipalPersonal(), pagina: 1, tamano: 999);

        Assert.Equal(200, beneficiarios.Count);
        Assert.Equal(205, total);
        Assert.Equal("205", controller.HttpContext.Response.Headers["X-Total-Count"]);
    }

    [Fact]
    public async Task List_RestrictsCommitteeLeaderToClaimedCommittee()
    {
        var comiteA = await CrearComiteAsync();
        var comiteB = await CrearComiteAsync();
        await AgregarBeneficiariosAsync(comiteA, 2, 1);
        await AgregarBeneficiariosAsync(comiteB, 2, 10);
        _context.ChangeTracker.Clear();

        var (beneficiarios, total, _) =
            await ConsultarListaAsync(PrincipalDirigente(comiteA), pagina: 1, tamano: 50);

        Assert.Equal(2, beneficiarios.Count);
        Assert.Equal(2, total);
        Assert.All(beneficiarios, beneficiario => Assert.Equal(comiteA, beneficiario.ComiteId));
    }

    [Fact]
    public async Task GetEndpoints_DoNotWriteAuditOrAlertRows()
    {
        var comiteId = await CrearComiteAsync();
        var ids = await AgregarBeneficiariosAsync(comiteId, 1);
        _context.ChangeTracker.Clear();
        _commandCounter.Reset();
        var controller = CrearController(PrincipalPersonal());

        Assert.IsType<OkObjectResult>(
            (await controller.Get(1, 50, CancellationToken.None)).Result);
        Assert.IsType<OkObjectResult>(
            (await controller.GetPorDni("10000001", CancellationToken.None)).Result);
        Assert.IsType<OkObjectResult>(
            (await controller.GetPorId(ids[0], CancellationToken.None)).Result);

        Assert.Equal(0, _commandCounter.WriteCount);
        Assert.Empty(await _context.HistorialCambios.ToListAsync());
        Assert.Empty(await _context.AlertasDuplicados.ToListAsync());
    }

    [Fact]
    public async Task List_UsesFixedNumberOfQueriesForTenAndTwoHundredRows()
    {
        var comiteId = await CrearComiteAsync();
        await AgregarBeneficiariosAsync(comiteId, 10);
        _context.ChangeTracker.Clear();
        _commandCounter.Reset();

        await ConsultarListaAsync(PrincipalPersonal(), pagina: 1, tamano: 50);
        var queriesForTenRows = _commandCounter.ReadCount;

        await AgregarBeneficiariosAsync(comiteId, 190, 11);
        _context.ChangeTracker.Clear();
        _commandCounter.Reset();

        await ConsultarListaAsync(PrincipalPersonal(), pagina: 1, tamano: 50);
        var queriesForTwoHundredRows = _commandCounter.ReadCount;

        Assert.Equal(2, queriesForTenRows);
        Assert.Equal(queriesForTenRows, queriesForTwoHundredRows);
    }

    private async Task<(IReadOnlyList<BeneficiarioDto> Beneficiarios, int Total, BeneficiariosApiController Controller)>
        ConsultarListaAsync(ClaimsPrincipal principal, int pagina, int tamano)
    {
        var controller = CrearController(principal);
        var respuesta = await controller.Get(pagina, tamano, CancellationToken.None);
        var ok = Assert.IsType<OkObjectResult>(respuesta.Result);
        var beneficiarios = Assert.IsAssignableFrom<IReadOnlyList<BeneficiarioDto>>(ok.Value);
        var total = int.Parse(controller.Response.Headers["X-Total-Count"]!);
        return (beneficiarios, total, controller);
    }

    private BeneficiariosApiController CrearController(ClaimsPrincipal principal) =>
        new(
            new BeneficiarioService(
                new UnitOfWork(_context),
                new AuditoriaService(_context)),
            _context)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            }
        };

    private async Task<int> CrearComiteAsync()
    {
        var comite = new Comite { Nombre = $"Comite-{Guid.NewGuid():N}" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();
        return comite.Id;
    }

    private async Task<IReadOnlyList<int>> AgregarBeneficiariosAsync(
        int comiteId,
        int cantidad,
        int inicio = 1)
    {
        var beneficiarios = Enumerable.Range(inicio, cantidad)
            .Select(indice => new Beneficiario
            {
                Dni = (10_000_000 + indice).ToString(),
                Nombres = $"Nombre {indice}",
                Apellidos = "Apellido",
                ComiteId = comiteId
            })
            .ToArray();
        await _context.Beneficiarios.AddRangeAsync(beneficiarios);
        await _context.SaveChangesAsync();
        return beneficiarios.Select(beneficiario => beneficiario.Id).ToArray();
    }

    private static ClaimsPrincipal PrincipalPersonal() =>
        new(new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, IdentityRoles.PersonalSubGerencia)],
            "Test"));

    private static ClaimsPrincipal PrincipalDirigente(int comiteId) =>
        new(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Role, IdentityRoles.DirigenteComite),
                new Claim(IdentityClaimTypes.ComiteId, comiteId.ToString())
            ],
            "Test"));

    private sealed class SqlCommandCounter : DbCommandInterceptor
    {
        private readonly ConcurrentQueue<string> _commands = new();
        public int ReadCount => _commands.Count(command =>
            command.Contains("SELECT", StringComparison.OrdinalIgnoreCase));

        public int WriteCount => _commands.Count(command =>
            command.Contains("INSERT", StringComparison.OrdinalIgnoreCase)
            || command.Contains("UPDATE", StringComparison.OrdinalIgnoreCase)
            || command.Contains("DELETE", StringComparison.OrdinalIgnoreCase)
            || command.Contains("MERGE", StringComparison.OrdinalIgnoreCase));

        public void Reset()
        {
            while (_commands.TryDequeue(out _))
            {
            }
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            _commands.Enqueue(command.CommandText);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            _commands.Enqueue(command.CommandText);
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
