using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion.Entities;

namespace Proyecto.Modules.Autenticacion.Services;

public sealed class DirigenteAccountService(
    AppDbContext context,
    UserManager<ApplicationUser> userManager)
{
    private const string Mayusculas = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Minusculas = "abcdefghijkmnopqrstuvwxyz";
    private const string Digitos = "23456789";
    private const string Simbolos = "!@$%*?";
    private const string Caracteres = Mayusculas + Minusculas + Digitos + Simbolos;

    public async Task<CrearDirigenteResultado> CrearAsync(
        string usuario,
        string correo,
        int comiteId,
        string actorId,
        CancellationToken cancellationToken = default)
    {
        if (!await context.Comites.AnyAsync(
                comite => comite.Id == comiteId && comite.Activo,
                cancellationToken))
        {
            return new CrearDirigenteResultado(
                IdentityResult.Failed(new IdentityError
                {
                    Code = "InactiveCommittee",
                    Description = "Seleccione un comité activo."
                }),
                null,
                null);
        }

        var contrasena = GenerarContrasenaTemporal();
        var ahora = DateTimeOffset.UtcNow;
        var dirigente = new ApplicationUser
        {
            UserName = usuario.Trim(),
            Email = correo.Trim(),
            EmailConfirmed = true,
            ComiteId = comiteId,
            Activo = true,
            DebeCambiarContrasena = true,
            CreadoPorUsuarioId = actorId,
            CreadoUtc = ahora
        };

        await using var transaccion = await context.Database.BeginTransactionAsync(cancellationToken);
        var resultado = await userManager.CreateAsync(dirigente, contrasena);
        if (!resultado.Succeeded)
        {
            await transaccion.RollbackAsync(cancellationToken);
            return new CrearDirigenteResultado(resultado, null, null);
        }

        resultado = await userManager.AddToRoleAsync(dirigente, IdentityRoles.DirigenteComite);
        if (!resultado.Succeeded)
        {
            await transaccion.RollbackAsync(cancellationToken);
            return new CrearDirigenteResultado(resultado, null, null);
        }

        await transaccion.CommitAsync(cancellationToken);
        return new CrearDirigenteResultado(resultado, dirigente, contrasena);
    }

    public async Task<RestablecerContrasenaResultado> RestablecerContrasenaAsync(
        string dirigenteId,
        string actorId,
        CancellationToken cancellationToken = default)
    {
        var dirigente = await userManager.FindByIdAsync(dirigenteId);
        if (dirigente is null
            || !await userManager.IsInRoleAsync(dirigente, IdentityRoles.DirigenteComite))
        {
            return new RestablecerContrasenaResultado(
                Error("DirigenteNotFound", "No se encontró la cuenta de dirigente."),
                null);
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(dirigente);
        var contrasena = GenerarContrasenaTemporal();
        var ahora = DateTimeOffset.UtcNow;
        dirigente.DebeCambiarContrasena = true;
        dirigente.ActualizadoPorUsuarioId = actorId;
        dirigente.ActualizadoUtc = ahora;

        await using var transaccion = await context.Database.BeginTransactionAsync(cancellationToken);
        var resultado = await userManager.ResetPasswordAsync(
            dirigente,
            token,
            contrasena);
        if (!resultado.Succeeded)
        {
            await transaccion.RollbackAsync(cancellationToken);
            return new RestablecerContrasenaResultado(resultado, null);
        }

        await transaccion.CommitAsync(cancellationToken);
        return new RestablecerContrasenaResultado(resultado, contrasena);
    }

    public async Task<IdentityResult> DesactivarAsync(
        string dirigenteId,
        string actorId,
        CancellationToken cancellationToken = default)
    {
        var dirigente = await userManager.FindByIdAsync(dirigenteId);
        if (dirigente is null
            || !await userManager.IsInRoleAsync(dirigente, IdentityRoles.DirigenteComite))
        {
            return Error("DirigenteNotFound", "No se encontró la cuenta de dirigente.");
        }

        dirigente.Activo = false;
        dirigente.ActualizadoPorUsuarioId = actorId;
        dirigente.ActualizadoUtc = DateTimeOffset.UtcNow;

        await using var transaccion = await context.Database.BeginTransactionAsync(cancellationToken);
        var resultado = await userManager.UpdateAsync(dirigente);
        if (!resultado.Succeeded)
        {
            await transaccion.RollbackAsync(cancellationToken);
            return resultado;
        }

        await userManager.UpdateSecurityStampAsync(dirigente);
        await transaccion.CommitAsync(cancellationToken);
        return resultado;
    }

    private static IdentityResult Error(string code, string description) =>
        IdentityResult.Failed(new IdentityError { Code = code, Description = description });

    private static string GenerarContrasenaTemporal()
    {
        var caracteres = new char[20];
        caracteres[0] = Mayusculas[RandomNumberGenerator.GetInt32(Mayusculas.Length)];
        caracteres[1] = Minusculas[RandomNumberGenerator.GetInt32(Minusculas.Length)];
        caracteres[2] = Digitos[RandomNumberGenerator.GetInt32(Digitos.Length)];
        caracteres[3] = Simbolos[RandomNumberGenerator.GetInt32(Simbolos.Length)];
        for (var index = 4; index < caracteres.Length; index++)
        {
            caracteres[index] = Caracteres[RandomNumberGenerator.GetInt32(Caracteres.Length)];
        }

        for (var index = caracteres.Length - 1; index > 0; index--)
        {
            var otherIndex = RandomNumberGenerator.GetInt32(index + 1);
            (caracteres[index], caracteres[otherIndex]) = (caracteres[otherIndex], caracteres[index]);
        }

        return new string(caracteres);
    }
}

public sealed record CrearDirigenteResultado(
    IdentityResult Resultado,
    ApplicationUser? Usuario,
    string? ContrasenaTemporal);

public sealed record RestablecerContrasenaResultado(
    IdentityResult Resultado,
    string? ContrasenaTemporal);
