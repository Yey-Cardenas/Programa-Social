using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Beneficiarios.Models;
using Proyecto.Models;
using Proyecto.Modules.Reportes.Interfaces;

namespace Proyecto.Controllers
{
    public class HomeController(
        AppDbContext context,
        IReportesService reportesService) : Controller
    {
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return View(new ResumenBeneficiariosViewModel
                {
                    TotalActivos = null,
                    TotalProgramas = null,
                    PorComite = null
                });
            }

            var esPersonal = User.IsInRole(IdentityRoles.PersonalSubGerencia);
            var esDirigente = !esPersonal && User.IsInRole(IdentityRoles.DirigenteComite);
            int? comiteId = null;
            if (esDirigente)
            {
                var claim = User.FindFirst(IdentityClaimTypes.ComiteId)?.Value;
                comiteId = int.TryParse(
                    claim,
                    System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var parsedComiteId)
                    ? parsedComiteId
                    : null;
            }

            var consultaBeneficiarios = context.Beneficiarios
                .AsNoTracking()
                .Where(item => item.Activo);
            if (esDirigente)
            {
                consultaBeneficiarios = comiteId.HasValue
                    ? consultaBeneficiarios.Where(item => item.ComiteId == comiteId.Value)
                    : consultaBeneficiarios.Where(_ => false);
            }

            var conteos = await consultaBeneficiarios
                .GroupBy(item => item.ComiteId)
                .Select(grupo => new { ComiteId = grupo.Key, Total = grupo.Count() })
                .ToDictionaryAsync(item => item.ComiteId, item => item.Total, cancellationToken);
            var consultaComites = context.Comites
                .AsNoTracking()
                .Select(item => new { item.Id, item.Nombre })
                .AsQueryable();
            if (esDirigente)
            {
                consultaComites = comiteId.HasValue
                    ? consultaComites.Where(comite => comite.Id == comiteId.Value)
                    : consultaComites.Where(_ => false);
            }

            var comites = await consultaComites
                .OrderBy(item => item.Nombre)
                .ToListAsync(cancellationToken);
            var porComite = comites.Select(comite => new ResumenComiteViewModel
            {
                Comite = comite.Nombre,
                Total = conteos.GetValueOrDefault(comite.Id)
            })
                .OrderByDescending(item => item.Total)
                .ThenBy(item => item.Comite)
                .ToList();
            var totalActivos = esDirigente
                ? porComite.Sum(item => item.Total)
                : await reportesService.ContarBeneficiariosActivosAsync(cancellationToken);
            var totalProgramas = await context.Programas.CountAsync(cancellationToken);
            var nombreProgramaPrincipal = await context.Programas
                .AsNoTracking()
                .OrderBy(programa => programa.Id)
                .Select(programa => programa.Nombre)
                .FirstOrDefaultAsync(cancellationToken);

            return View(new ResumenBeneficiariosViewModel
            {
                TotalActivos = totalActivos,
                PorComite = porComite,
                TotalProgramas = totalProgramas > 0 ? totalProgramas : null,
                NombreProgramaPrincipal = nombreProgramaPrincipal
            });
        }

        [Authorize]
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
