using System.Security.Cryptography;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Beneficiarios.Interfaces;
using Proyecto.Modules.Beneficiarios.Models;

namespace Proyecto.Controllers;

[ApiController]
[Authorize(Roles = IdentityRoles.DirigenteComite + "," + IdentityRoles.PersonalSubGerencia)]
[Route("api/beneficiarios")]
public sealed class BeneficiariosApiController(
    IBeneficiarioService beneficiarioService,
    AppDbContext context) : ControllerBase
{
    private const int ComiteSinAsignar = 0;
    private const int TamanoPaginaPredeterminado = 50;
    private const int TamanoPaginaMaximo = 200;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<BeneficiarioDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BeneficiarioDto>>> Get(
        [FromQuery] int pagina = 1,
        [FromQuery] int tamano = TamanoPaginaPredeterminado,
        CancellationToken cancellationToken = default)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, TamanoPaginaMaximo);
        var alcance = await ObtenerComiteAsync();
        var (beneficiarios, total) = await beneficiarioService.ListarApiAsync(
            alcance,
            pagina,
            tamano,
            cancellationToken);
        Response.Headers["X-Total-Count"] = total.ToString(CultureInfo.InvariantCulture);
        return Ok(beneficiarios);
    }

    [HttpGet("dni/{dni}")]
    [ProducesResponseType(typeof(BeneficiarioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BeneficiarioDto>> GetPorDni(
        string dni,
        CancellationToken cancellationToken)
    {
        var alcance = await ObtenerComiteAsync();
        var beneficiario = await beneficiarioService.ObtenerApiPorDniAsync(
            dni,
            alcance,
            cancellationToken);
        return beneficiario is null ? NotFound() : Ok(beneficiario);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(BeneficiarioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BeneficiarioDto>> GetPorId(
        int id,
        CancellationToken cancellationToken)
    {
        var alcance = await ObtenerComiteAsync();
        var beneficiario = await beneficiarioService.ObtenerApiAsync(id, alcance, cancellationToken);
        return beneficiario is null ? NotFound() : Ok(beneficiario);
    }

    [HttpPost]
    [ProducesResponseType(typeof(BeneficiarioDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BeneficiarioDto>> Post(
        BeneficiarioDto dto,
        CancellationToken cancellationToken,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey = null)
    {
        var usuarioId = ObtenerUsuarioId();
        if (usuarioId is null)
        {
            return Unauthorized();
        }

        var alcance = await ObtenerComiteAsync();
        Guid? idLocal = null;
        string? huellaContenido = null;
        if (idempotencyKey is not null)
        {
            if (!Guid.TryParseExact(idempotencyKey, "D", out var clave))
            {
                return BadRequest("La clave Idempotency-Key debe ser un UUID válido.");
            }

            idLocal = clave;
            huellaContenido = CalcularHuella(dto);
            var registroExistente = await context.RegistrosOfflineBeneficiarios
                .AsNoTracking()
                .Include(registro => registro.Beneficiario)
                .SingleOrDefaultAsync(
                    registro => registro.UsuarioId == usuarioId && registro.IdLocal == clave,
                    cancellationToken);
            if (registroExistente is not null)
            {
                if (alcance != null
                    && registroExistente.Beneficiario.ComiteId != alcance.Value)
                {
                    return Forbid();
                }
                if (!string.Equals(
                    registroExistente.HuellaContenido,
                    huellaContenido,
                    StringComparison.Ordinal))
                {
                    return Conflict("La clave local ya fue utilizada con otros datos.");
                }

                var resultadoGuardado = Mapear(registroExistente.Beneficiario);
                return CreatedAtAction(
                    nameof(GetPorId),
                    new { id = registroExistente.BeneficiarioId },
                    resultadoGuardado);
            }
        }

        if (alcance != null && dto.ComiteId != alcance)
        {
            return Forbid();
        }

        var beneficiario = Mapear(dto);
        var registrado = await beneficiarioService.RegistrarAsync(
            beneficiario,
            usuarioId,
            "Alta mediante API",
            cancellationToken,
            idLocal,
            huellaContenido);

        if (!registrado)
        {
            return Conflict("Ya existe una inscripción activa con el DNI indicado.");
        }

        return CreatedAtAction(nameof(GetPorId), new { id = beneficiario.Id }, Mapear(beneficiario));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Put(
        int id,
        BeneficiarioDto dto,
        CancellationToken cancellationToken)
    {
        var usuarioId = ObtenerUsuarioId();
        if (usuarioId is null)
        {
            return Unauthorized();
        }

        var alcance = await ObtenerComiteAsync();
        if (alcance != null && dto.ComiteId != alcance)
        {
            return Forbid();
        }

        var actualizado = await beneficiarioService.ActualizarAsync(
            id,
            Mapear(dto),
            usuarioId,
            "Modificacion mediante API",
            alcance,
            cancellationToken);

        if (!actualizado)
        {
            var existe = await beneficiarioService.ObtenerAsync(id, alcance, cancellationToken);
            return existe is null ? NotFound() : Conflict("El DNI ya tiene una inscripción activa.");
        }

        return NoContent();
    }

    [HttpPatch("{id:int}/inactivar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Inactivar(
        int id,
        BeneficiarioInactivarDto dto,
        CancellationToken cancellationToken)
    {
        var usuarioId = ObtenerUsuarioId();
        if (usuarioId is null)
        {
            return Unauthorized();
        }

        var alcance = await ObtenerComiteAsync();
        var inactivado = await beneficiarioService.InactivarAsync(
            id,
            usuarioId,
            dto.Motivo,
            alcance,
            cancellationToken);

        return inactivado ? NoContent() : NotFound();
    }

    private Task<int?> ObtenerComiteAsync()
    {
        if (User.IsInRole(IdentityRoles.PersonalSubGerencia))
        {
            return Task.FromResult<int?>(null);
        }

        var comite = User.FindFirstValue(IdentityClaimTypes.ComiteId);
        return Task.FromResult<int?>(int.TryParse(
            comite,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var comiteId) ? comiteId : ComiteSinAsignar);
    }

    private string? ObtenerUsuarioId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private static Beneficiario Mapear(BeneficiarioDto dto) =>
        new()
        {
            Id = dto.Id,
            Dni = dto.Dni,
            Nombres = dto.Nombres,
            Apellidos = dto.Apellidos,
            Direccion = dto.Direccion,
            ComiteId = dto.ComiteId,
            Activo = dto.Activo,
            Programas = dto.ProgramaId.HasValue
                ? [new Programa { Id = dto.ProgramaId.Value, Nombre = string.Empty }]
                : []
        };

    private static BeneficiarioDto Mapear(Beneficiario beneficiario) =>
        new()
        {
            Id = beneficiario.Id,
            Dni = beneficiario.Dni,
            Nombres = beneficiario.Nombres,
            Apellidos = beneficiario.Apellidos,
            Direccion = beneficiario.Direccion,
            ComiteId = beneficiario.ComiteId,
            ProgramaId = beneficiario.Programas.FirstOrDefault()?.Id,
            Activo = beneficiario.Activo
        };

    private static string CalcularHuella(BeneficiarioDto dto)
    {
        var contenido = JsonSerializer.SerializeToUtf8Bytes(new
        {
            dto.Dni,
            dto.Nombres,
            dto.Apellidos,
            dto.Direccion,
            dto.ComiteId,
            dto.ProgramaId
        });
        return Convert.ToHexString(SHA256.HashData(contenido));
    }
}
