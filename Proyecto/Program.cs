using Azure.Storage.Blobs;
using Azure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using System.IO.Compression;
using Proyecto.Data.Interfaces;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Autenticacion.Services;
using Proyecto.Modules.Beneficiarios.Interfaces;
using Proyecto.Modules.Beneficiarios.Services;
using Proyecto.Modules.Duplicados.Interfaces;
using Proyecto.Modules.Duplicados.Services;
using Proyecto.Modules.Notificaciones.Interfaces;
using Proyecto.Modules.Notificaciones.Services;
using Proyecto.Modules.Revalidacion.Interfaces;
using Proyecto.Modules.Revalidacion.Services;
using Proyecto.Modules.Reportes.Interfaces;
using Proyecto.Modules.Reportes.Services;
using Proyecto.Modules.Staging.Interfaces;
using Proyecto.Modules.Staging.Services;
using Proyecto.Data;
using Proyecto.Shared.Auditoria;
using Proyecto.Shared;
using Proyecto.Modules.Beneficiarios.Data;
using Proyecto.Modules.Beneficiarios.Swagger;
using Proyecto.Modules.Autenticacion.Filters;
using Proyecto.Modules.InscripcionDigital.Interfaces;
using Proyecto.Modules.InscripcionDigital.Services;

var builder = WebApplication.CreateBuilder(args);

// Validar el secreto OTP antes de iniciar en producciÃ³n.
if (!builder.Environment.IsDevelopment())
{
    var otpSecret = builder.Configuration["Otp:ClaveSecreta"];
    if (string.IsNullOrWhiteSpace(otpSecret) ||
        System.Text.Encoding.UTF8.GetByteCount(otpSecret) < 32)
    {
        throw new InvalidOperationException(
            "ProducciÃ³n requiere Otp:ClaveSecreta configurada con al menos 32 bytes.");
    }
}

// Add services to the container.
builder.Services.AddScoped<AccountStateFilter>();
builder.Services.AddControllersWithViews(options =>
    options.Filters.AddService<AccountStateFilter>());
builder.Services.AddMemoryCache();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes =
    [
        "application/json",
        "application/problem+json",
        "text/json"
    ];
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});
builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
    options.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(options =>
    options.Level = CompressionLevel.Fastest);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

builder.Services.AddDbContextPool<AppDbContext>(
    options => options.UseSqlServer(connectionString),
    poolSize: 200);
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
        options.User.RequireUniqueEmail = true)
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();
builder.Services.AddScoped<
    IUserClaimsPrincipalFactory<ApplicationUser>,
    ApplicationUserClaimsPrincipalFactory>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddAuthorization(options =>
    options.AddPolicy("ComiteAccess", policy =>
        policy.RequireAuthenticatedUser()
            .AddRequirements(new ComiteAccessRequirement())));
builder.Services.AddScoped<IAuthorizationHandler, ComiteAccessHandler>();
builder.Services.AddSwaggerGen(options =>
{
    options.OperationFilter<BeneficiariosApiOperationFilter>();
});
builder.Services.AddSingleton<ReportCacheVersion>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<DirigenteAccountService>();
builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();
builder.Services.AddScoped<IBeneficiarioService, BeneficiarioService>();
builder.Services.AddScoped<IDuplicateDetectionService, DuplicateDetectionService>();
builder.Services.AddScoped<IAlertasDuplicadosService, AlertasDuplicadosService>();
builder.Services.AddScoped<IRevalidacionService, RevalidacionService>();
builder.Services.AddScoped<IReportesService, ReportesService>();
builder.Services.AddScoped<INotificacionService, NotificacionService>();
builder.Services.AddScoped<INotificador, NotificadorSimulado>();
builder.Services.AddScoped<INotificacionesService, NotificacionesService>();
builder.Services.AddHostedService<RevalidacionBackgroundService>();
builder.Services.AddScoped<IStagingService, StagingService>();
builder.Services.AddScoped<ISesionCiudadanaService, SesionCiudadanaService>();
builder.Services.AddScoped<SesionCiudadanaService>(); // concrete for CrearSesionConCodigoAsync

// OTP sender: Telesign en producciÃ³n, simulado en desarrollo
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<IOtpSender, OtpSenderSimulado>();
}
else
{
    builder.Services.AddHttpClient<IOtpSender, TelesignSmsSender>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(15);
    });
}
builder.Services.AddScoped<ISolicitudInscripcionService, SolicitudInscripcionService>();
builder.Services.AddScoped<ISolicitudRevalidacionService, SolicitudRevalidacionService>();
if (builder.Environment.IsDevelopment())
{
    // Desarrollo: almacenamiento local.
    builder.Services.AddScoped<IDocumentoService>(sp =>
        new DocumentoService(
            sp.GetRequiredService<AppDbContext>(),
            sp.GetRequiredService<IConfiguration>()));
}
else
{
    // Producción: Azure Blob mediante identidad administrada.
    var proveedorDocumentos =
        builder.Configuration["Documentos:Proveedor"];

    if (!string.Equals(
        proveedorDocumentos,
        "AzureBlob",
        StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            "Producción requiere Documentos:Proveedor=AzureBlob.");
    }

    var cuentaUrl = builder.Configuration["Documentos:CuentaUrl"];

    if (!Uri.TryCreate(cuentaUrl, UriKind.Absolute, out var blobUri) ||
        blobUri.Scheme != Uri.UriSchemeHttps)
    {
        throw new InvalidOperationException(
            "Documentos:CuentaUrl debe ser una URL HTTPS válida de Azure Blob.");
    }

    builder.Services.AddSingleton(_ =>
        new BlobServiceClient(
            blobUri,
            new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned)));

    builder.Services.AddScoped<IDocumentoService>(sp =>
        new DocumentoService(
            sp.GetRequiredService<AppDbContext>(),
            sp.GetRequiredService<IConfiguration>(),
            sp.GetRequiredService<BlobServiceClient>()));
}
builder.Services.AddScoped<
    Proyecto.Modules.InscripcionDigital.Interfaces.INotificacionCiudadanoService,
    Proyecto.Modules.InscripcionDigital.Services.NotificacionCiudadanoService>();

var app = builder.Build();

// Necesario para que HTTPS y cookies funcionen correctamente detrÃ¡s del
// load balancer de Azure App Service (el SSL termina antes de llegar al contenedor).
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

await RoleSeeder.EnsureRolesAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = PwaStaticFiles.CreateContentTypeProvider()
});
app.UseResponseCompression();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Rutas cortas de los dos portales independientes
app.MapControllerRoute(
    name: "portalTrabajadores",
    pattern: "PortalTrabajadores",
    defaults: new { controller = "PortalTrabajadores", action = "Index" });

app.MapControllerRoute(
    name: "portalCiudadano",
    pattern: "PortalCiudadano",
    defaults: new { controller = "PortalCiudadano", action = "Index" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
