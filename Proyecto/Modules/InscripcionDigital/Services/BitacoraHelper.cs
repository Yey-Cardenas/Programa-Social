using Proyecto.Data;
using Proyecto.Modules.InscripcionDigital.Entities;

namespace Proyecto.Modules.InscripcionDigital.Services;

internal static class BitacoraHelper
{
    internal static void Registrar(
        AppDbContext context,
        TipoSolicitudBitacora tipo,
        int solicitudId,
        EstadoSolicitud? anterior,
        EstadoSolicitud nuevo,
        string actor,
        TipoActorBitacora tipoActor,
        string? ip = null,
        string? notas = null)
    {
        context.BitacoraInscripcion.Add(new BitacoraInscripcionDigital
        {
            TipoSolicitud = tipo,
            SolicitudId = solicitudId,
            EstadoAnterior = anterior,
            EstadoNuevo = nuevo,
            Actor = actor,
            TipoActor = tipoActor,
            FechaUtc = DateTimeOffset.UtcNow,
            IpOrigen = ip,
            Notas = notas
        });
    }

    internal static string NumeroSeguimiento()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var bytes = new byte[12];
        System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
        return new string(bytes.Select(b => chars[b % chars.Length]).ToArray());
    }
}
