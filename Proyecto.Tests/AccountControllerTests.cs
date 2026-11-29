using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Proyecto.Controllers;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Autenticacion.Services;
using Proyecto.Modules.Beneficiarios.Entities;
using Xunit;

namespace Proyecto.Tests;

public sealed class AccountTestDatabaseFixture : IAsyncLifetime
{
    private readonly string _connectionString =
        $"Server=(localdb)\\MSSQLLocalDB;Database=ProyectoAccountTests_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True";
    public ServiceProvider Provider { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddHttpContextAccessor();
        services.AddControllersWithViews();
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(_connectionString));
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.SignIn.RequireConfirmedEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 3;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();
        services.AddScoped<DirigenteAccountService>();
        Provider = services.BuildServiceProvider();

        using var scope = Provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
        await RoleSeeder.EnsureRolesAsync(Provider);
    }

    public async Task DisposeAsync()
    {
        using (var scope = Provider.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureDeletedAsync();
        }

        await Provider.DisposeAsync();
    }
}

public sealed class AccountControllerTests(AccountTestDatabaseFixture fixture)
    : IClassFixture<AccountTestDatabaseFixture>
{
    private readonly ServiceProvider _provider = fixture.Provider;

    [Fact]
    public async Task Login_WithNewDirigenteTemporaryPassword_SucceedsAndRequiresPasswordChange()
    {
        using var scope = _provider.CreateScope();
        var services = scope.ServiceProvider;
        var context = services.GetRequiredService<AppDbContext>();
        var comite = new Comite { Nombre = "Comité de prueba" };
        context.Comites.Add(comite);
        await context.SaveChangesAsync();

        var resultado = await services.GetRequiredService<DirigenteAccountService>()
            .CrearAsync("dirigente.temporal", "dirigente.temporal@local.test", comite.Id, "personal-1");

        Assert.True(resultado.Resultado.Succeeded);
        var dirigente = Assert.IsType<ApplicationUser>(resultado.Usuario);
        var contrasena = Assert.IsType<string>(resultado.ContrasenaTemporal);
        Assert.Equal(12, contrasena.Length);
        Assert.DoesNotContain(contrasena, caracter => "l1IO0".Contains(caracter));
        Assert.True(dirigente.EmailConfirmed);
        Assert.True(dirigente.LockoutEnabled);
        Assert.True(dirigente.Activo);
        Assert.Equal(comite.Id, dirigente.ComiteId);
        Assert.True(dirigente.DebeCambiarContrasena);
        Assert.True(await services.GetRequiredService<UserManager<ApplicationUser>>()
            .IsInRoleAsync(dirigente, IdentityRoles.DirigenteComite));
        Assert.True(await services.GetRequiredService<UserManager<ApplicationUser>>()
            .CheckPasswordAsync(dirigente, contrasena));

        var result = await CrearController(services).Login(new LoginViewModel
        {
            Usuario = $" {dirigente.UserName} ",
            Contrasena = contrasena
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(AccountController.ChangePassword), redirect.ActionName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Login_AcceptsUsernameOrEmail(bool useEmail)
    {
        using var scope = _provider.CreateScope();
        var usuario = await CrearUsuarioAsync(
            scope.ServiceProvider,
            $"usuario.prueba.{Guid.NewGuid():N}");

        var result = await CrearController(scope.ServiceProvider).Login(new LoginViewModel
        {
            Usuario = useEmail ? usuario.Email! : usuario.UserName!,
            Contrasena = "Correcta!123"
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);
    }

    [Fact]
    public async Task Login_ShowsLockedOutMessageForLockedUser()
    {
        using var scope = _provider.CreateScope();
        var usuario = await CrearUsuarioAsync(scope.ServiceProvider, "bloqueado");
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.True((await userManager.SetLockoutEndDateAsync(
            usuario,
            DateTimeOffset.UtcNow.AddMinutes(10))).Succeeded);

        var message = await ObtenerMensajeAsync(
            scope.ServiceProvider,
            usuario.UserName!,
            "Correcta!123");

        Assert.Equal(
            "Cuenta bloqueada temporalmente por intentos fallidos. Intente más tarde o comuníquese con Subgerencia.",
            message);
    }

    [Fact]
    public async Task Login_RejectsInactiveAccountWithSpecificMessage()
    {
        using var scope = _provider.CreateScope();
        var usuario = await CrearUsuarioAsync(scope.ServiceProvider, "desactivado", activo: false);

        var message = await ObtenerMensajeAsync(
            scope.ServiceProvider,
            usuario.UserName!,
            "Correcta!123");

        Assert.Equal("La cuenta está desactivada.", message);
    }

    [Fact]
    public async Task Login_UsesSameGenericMessageForUnknownUserAndWrongPassword()
    {
        using var scope = _provider.CreateScope();
        await CrearUsuarioAsync(scope.ServiceProvider, "usuario.conocido");

        var unknownUserMessage = await ObtenerMensajeAsync(
            scope.ServiceProvider,
            "usuario.inexistente",
            "Correcta!123");
        var wrongPasswordMessage = await ObtenerMensajeAsync(
            scope.ServiceProvider,
            "usuario.conocido",
            "Incorrecta!123");

        Assert.Equal("Usuario o contraseña incorrectos", unknownUserMessage);
        Assert.Equal(unknownUserMessage, wrongPasswordMessage);
    }

    [Fact]
    public async Task Login_ShowsNotAllowedMessageForUnconfirmedEmail()
    {
        using var scope = _provider.CreateScope();
        var usuario = await CrearUsuarioAsync(
            scope.ServiceProvider,
            "sin.confirmar",
            emailConfirmed: false);

        var message = await ObtenerMensajeAsync(
            scope.ServiceProvider,
            usuario.UserName!,
            "Correcta!123");

        Assert.Equal("La cuenta no está habilitada. Comuníquese con Subgerencia.", message);
    }

    private static async Task<ApplicationUser> CrearUsuarioAsync(
        IServiceProvider services,
        string nombre,
        bool activo = true,
        bool emailConfirmed = true)
    {
        var usuario = new ApplicationUser
        {
            UserName = nombre,
            Email = $"{nombre}@local.test",
            EmailConfirmed = emailConfirmed,
            LockoutEnabled = true,
            Activo = activo
        };
        var resultado = await services.GetRequiredService<UserManager<ApplicationUser>>()
            .CreateAsync(usuario, "Correcta!123");
        Assert.True(resultado.Succeeded, string.Join("; ", resultado.Errors.Select(error => error.Description)));
        return usuario;
    }

    private static AccountController CrearController(IServiceProvider services)
    {
        var httpContext = new DefaultHttpContext
        {
            RequestServices = services
        };
        httpContext.Request.Scheme = "http";
        services.GetRequiredService<IHttpContextAccessor>().HttpContext = httpContext;
        var controllerContext = new ControllerContext
        {
            HttpContext = httpContext,
            RouteData = new RouteData(),
            ActionDescriptor = new ControllerActionDescriptor
            {
                ControllerName = "Account",
                ActionName = "Login"
            }
        };
        var controller = new AccountController(
            services.GetRequiredService<SignInManager<ApplicationUser>>(),
            services.GetRequiredService<UserManager<ApplicationUser>>(),
            services.GetRequiredService<ILogger<AccountController>>())
        {
            ControllerContext = controllerContext
        };
        controller.Url = new UrlHelper(controller.ControllerContext);
        return controller;
    }

    private static async Task<string> ObtenerMensajeAsync(
        IServiceProvider services,
        string identificador,
        string contrasena)
    {
        var controller = CrearController(services);
        var result = await controller.Login(new LoginViewModel
        {
            Usuario = identificador,
            Contrasena = contrasena
        });
        Assert.IsType<ViewResult>(result);
        return Assert.Single(controller.ModelState[string.Empty]!.Errors).ErrorMessage;
    }
}
