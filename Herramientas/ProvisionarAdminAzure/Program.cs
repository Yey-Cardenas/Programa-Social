
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Proyecto.Data;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Autenticacion.Entities;

// ============================================================
// CONFIGURACIÓN DE PRODUCCIÓN
// ============================================================

const string servidorEsperado =
    "sql-programa-social-prod.database.windows.net";

const string baseDatosEsperada = "ProgramaSocialDB";
const string usuarioEsperado = "admin.subgerencia";
const string correoEsperado = "admin@munihuamanga.gob.pe";

// ============================================================
// ENCABEZADO
// ============================================================

Console.WriteLine("==============================================");
Console.WriteLine("   PROVISIONAMIENTO DEL ADMINISTRADOR");
Console.WriteLine("==============================================");
Console.WriteLine();

// ============================================================
// EJECUTAR AZURE CLI EN WINDOWS
// ============================================================

string EjecutarAzure(string argumentos)
{
    string rutaCmd =
        Environment.GetEnvironmentVariable("ComSpec")
        ?? @"C:\Windows\System32\cmd.exe";

    var inicio = new ProcessStartInfo
    {
        FileName = rutaCmd,
        Arguments = "/d /c az " + argumentos,
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        CreateNoWindow = true
    };

    using var proceso = Process.Start(inicio)
        ?? throw new Exception(
            "No se pudo iniciar Azure CLI."
        );

    Task<string> tareaSalida =
        proceso.StandardOutput.ReadToEndAsync();

    Task<string> tareaError =
        proceso.StandardError.ReadToEndAsync();

    proceso.WaitForExit();

    string salida =
        tareaSalida.GetAwaiter().GetResult();

    string error =
        tareaError.GetAwaiter().GetResult();

    if (proceso.ExitCode != 0)
    {
        throw new Exception(
            $"Error de Azure CLI: {error.Trim()}"
        );
    }

    return salida;
}

// ============================================================
// PROCESO PRINCIPAL
// ============================================================

try
{
    // --------------------------------------------------------
    // 1. VERIFICAR SESIÓN DE AZURE
    // --------------------------------------------------------

    Console.WriteLine("[1/8] Verificando sesión de Azure CLI...");

    string cuentaJson = EjecutarAzure(
        "account show --output json"
    );

    using var cuenta = JsonDocument.Parse(cuentaJson);

    string estado = cuenta.RootElement
        .GetProperty("state")
        .GetString() ?? "";

    string suscripcion = cuenta.RootElement
        .GetProperty("name")
        .GetString() ?? "";

    if (!estado.Equals(
        "Enabled",
        StringComparison.OrdinalIgnoreCase))
    {
        throw new Exception(
            "La suscripción de Azure no está habilitada."
        );
    }

    Console.WriteLine("Sesión de Azure verificada.");
    Console.WriteLine($"Suscripción: {suscripcion}");

    // --------------------------------------------------------
    // 2. OBTENER TOKEN PARA AZURE SQL
    // --------------------------------------------------------

    Console.WriteLine();
    Console.WriteLine("[2/8] Obteniendo acceso a Azure SQL...");

    string tokenJson = EjecutarAzure(
        "account get-access-token --resource https://database.windows.net/ --output json"
    );

    using var tokenDocumento =
        JsonDocument.Parse(tokenJson);

    string token = tokenDocumento.RootElement
        .GetProperty("accessToken")
        .GetString()
        ?? throw new Exception(
            "No se pudo obtener el token de Azure SQL."
        );

    // --------------------------------------------------------
    // 3. PREPARAR CONEXIÓN
    // --------------------------------------------------------

    var connectionString = new SqlConnectionStringBuilder
    {
        DataSource = servidorEsperado,
        InitialCatalog = baseDatosEsperada,
        Encrypt = true,
        TrustServerCertificate = false,
        ConnectTimeout = 30
    }.ConnectionString;

    await using var conexion =
        new SqlConnection(connectionString)
        {
            AccessToken = token
        };

    await conexion.OpenAsync();

    // --------------------------------------------------------
    // 4. VERIFICAR SERVIDOR Y BASE DE DATOS
    // --------------------------------------------------------

    Console.WriteLine();
    Console.WriteLine("[3/8] Verificando destino de producción...");

    await using (var comando = conexion.CreateCommand())
    {
        comando.CommandText = """
            SELECT
                DB_NAME(),
                CAST(SERVERPROPERTY('ServerName') AS nvarchar(128));
            """;

        await using var lector =
            await comando.ExecuteReaderAsync();

        if (!await lector.ReadAsync())
        {
            throw new Exception(
                "No se pudo verificar el destino."
            );
        }

        string baseDatosReal = lector.GetString(0);
        string servidorReal = lector.GetString(1);

        if (!baseDatosReal.Equals(
                baseDatosEsperada,
                StringComparison.OrdinalIgnoreCase)
            ||
            !servidorReal.Contains(
                "sql-programa-social-prod",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new Exception(
                $"Destino incorrecto. Servidor: {servidorReal}; " +
                $"Base de datos: {baseDatosReal}"
            );
        }

        Console.WriteLine($"Servidor: {servidorReal}");
        Console.WriteLine($"Base de datos: {baseDatosReal}");
    }

    await conexion.CloseAsync();

    Console.WriteLine(
        "Destino de producción verificado."
    );

    // --------------------------------------------------------
    // 5. CONFIRMACIÓN DE PRODUCCIÓN
    // --------------------------------------------------------

    Console.WriteLine();
    Console.WriteLine("==============================================");
    Console.WriteLine("ATENCIÓN: OPERACIÓN EN PRODUCCIÓN");
    Console.WriteLine("==============================================");

    Console.WriteLine($"Servidor: {servidorEsperado}");
    Console.WriteLine($"Base de datos: {baseDatosEsperada}");
    Console.WriteLine($"Usuario: {usuarioEsperado}");
    Console.WriteLine($"Correo: {correoEsperado}");
    Console.WriteLine();

    Console.Write(
        "Escribe CREAR EN PRODUCCION para continuar: "
    );

    string confirmacion = Console.ReadLine() ?? "";

    if (confirmacion != "CREAR EN PRODUCCION")
    {
        throw new Exception(
            "Operación cancelada. No se creó ningún usuario."
        );
    }

    // --------------------------------------------------------
    // 6. CONFIGURAR IDENTITY Y ENTITY FRAMEWORK
    // --------------------------------------------------------

    Console.WriteLine();
    Console.WriteLine("[4/8] Configurando servicios de Identity...");

    var servicios = new ServiceCollection();

    // CORRECCIÓN: Identity necesita DataProtection
    // para sus proveedores de tokens.
    servicios.AddDataProtection();

    servicios.AddLogging(configuracion =>
        configuracion.AddConsole());

    servicios.AddDbContext<AppDbContext>(opciones =>
    {
        var conexionEF =
            new SqlConnection(connectionString)
            {
                AccessToken = token
            };

        opciones.UseSqlServer(conexionEF);
    });

    servicios.AddIdentityCore<ApplicationUser>()
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders();

    await using var proveedor =
        servicios.BuildServiceProvider();

    var db =
        proveedor.GetRequiredService<AppDbContext>();

    var usuarios =
        proveedor.GetRequiredService<UserManager<ApplicationUser>>();

    var roles =
        proveedor.GetRequiredService<RoleManager<IdentityRole>>();

    if (!await db.Database.CanConnectAsync())
    {
        throw new Exception(
            "No se pudo conectar mediante Entity Framework."
        );
    }

    // --------------------------------------------------------
    // 7. VALIDAR ROL Y USUARIOS
    // --------------------------------------------------------

    Console.WriteLine();
    Console.WriteLine("[5/8] Validando rol y usuarios existentes...");

    string rolAdministrador =
        IdentityRoles.PersonalSubGerencia;

    if (!await roles.RoleExistsAsync(rolAdministrador))
    {
        throw new Exception(
            $"No existe el rol {rolAdministrador}. " +
            "No se creará el administrador."
        );
    }

    // Protección: no continuar si ya existen usuarios.
    if (await usuarios.Users.AnyAsync())
    {
        throw new Exception(
            "La base de datos ya contiene usuarios. " +
            "Se cancela por seguridad. " +
            "No se modificará ningún usuario existente."
        );
    }

    if (await usuarios.FindByNameAsync(usuarioEsperado) != null)
    {
        throw new Exception(
            "El nombre de usuario ya existe."
        );
    }

    if (await usuarios.FindByEmailAsync(correoEsperado) != null)
    {
        throw new Exception(
            "El correo electrónico ya existe."
        );
    }

    Console.WriteLine("Rol y usuarios validados.");

    // --------------------------------------------------------
    // 8. GENERAR CONTRASEÑA TEMPORAL
    // --------------------------------------------------------

    Console.WriteLine();
    Console.WriteLine("[6/8] Generando contraseña temporal...");

    const string caracteres =
        "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%&*";

    string GenerarContrasena()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);

        return new string(
            bytes.Select(b =>
                caracteres[b % caracteres.Length]
            ).ToArray()
        );
    }

    string contrasenaTemporal = GenerarContrasena();

    // --------------------------------------------------------
    // CREAR ADMINISTRADOR
    // --------------------------------------------------------

    var administrador = new ApplicationUser
    {
        UserName = usuarioEsperado,
        Email = correoEsperado,
        EmailConfirmed = true,
        LockoutEnabled = true,
        Activo = true,
        DebeCambiarContrasena = true,
        CreadoUtc = DateTime.UtcNow,
        ComiteId = null
    };

    Console.WriteLine("[7/8] Creando administrador...");

    await using var transaccion =
        await db.Database.BeginTransactionAsync();

    var resultadoCreacion = await usuarios.CreateAsync(
        administrador,
        contrasenaTemporal
    );

    if (!resultadoCreacion.Succeeded)
    {
        string errores = string.Join(
            "; ",
            resultadoCreacion.Errors.Select(
                e => e.Description
            )
        );

        throw new Exception(
            $"No se pudo crear el usuario: {errores}"
        );
    }

    // Asignar rol administrativo.
    var resultadoRol = await usuarios.AddToRoleAsync(
        administrador,
        rolAdministrador
    );

    if (!resultadoRol.Succeeded)
    {
        string errores = string.Join(
            "; ",
            resultadoRol.Errors.Select(
                e => e.Description
            )
        );

        throw new Exception(
            $"No se pudo asignar el rol: {errores}"
        );
    }

    await transaccion.CommitAsync();

    // --------------------------------------------------------
    // VERIFICACIÓN FINAL
    // --------------------------------------------------------

    var usuarioVerificado =
        await usuarios.FindByNameAsync(usuarioEsperado);

    if (usuarioVerificado == null)
    {
        throw new Exception(
            "No se pudo verificar el administrador creado. " +
            "No vuelvas a ejecutar el aprovisionamiento."
        );
    }

    bool tieneRol = await usuarios.IsInRoleAsync(
        usuarioVerificado,
        rolAdministrador
    );

    if (!tieneRol)
    {
        throw new Exception(
            "El administrador fue creado, pero no se pudo " +
            "verificar su rol. No vuelvas a ejecutar el aprovisionamiento."
        );
    }

    // --------------------------------------------------------
    // RESULTADO
    // --------------------------------------------------------

    Console.WriteLine();
    Console.WriteLine("==============================================");
    Console.WriteLine("ADMINISTRADOR CREADO CORRECTAMENTE");
    Console.WriteLine("==============================================");

    Console.WriteLine($"Usuario: {usuarioEsperado}");
    Console.WriteLine($"Correo: {correoEsperado}");
    Console.WriteLine($"Rol: {rolAdministrador}");
    Console.WriteLine("Estado: Activo");
    Console.WriteLine("Cambio de contraseña obligatorio: Sí");

    Console.WriteLine();
    Console.WriteLine("CONTRASEÑA TEMPORAL:");
    Console.WriteLine(contrasenaTemporal);

    Console.WriteLine();
    Console.WriteLine(
        "Guarda esta contraseña en un lugar seguro."
    );

    Console.WriteLine(
        "No la compartas ni la publiques."
    );
}
catch (Exception ex)
{
    Console.WriteLine();
    Console.WriteLine("==============================================");
    Console.WriteLine("PROCESO CANCELADO O CON ERROR");
    Console.WriteLine("==============================================");

    Console.WriteLine(ex.Message);

    Environment.ExitCode = 1;
}
