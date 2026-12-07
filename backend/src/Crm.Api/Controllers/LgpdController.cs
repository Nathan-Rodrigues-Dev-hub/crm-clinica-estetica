using Crm.Api.Common;
using Crm.Application.Features.Lgpd;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crm.Api.Controllers;

[Authorize(Roles = Roles.AdminOuSuperAdmin)]
public class LgpdController : ApiControllerBase
{
    private readonly LgpdService _service;

    public LgpdController(LgpdService service) => _service = service;

    /// <summary>Direito ao esquecimento: anonimiza o paciente e remove mídias (com trilha de auditoria).</summary>
    [HttpPost("pacientes/{id:guid}/anonimizar")]
    public async Task<IActionResult> Anonimizar(Guid id, [FromBody] AnonimizarRequest req, CancellationToken ct)
        => ToResponse(await _service.AnonimizarPacienteAsync(id, req, ct));

    /// <summary>Quem acessou ou alterou os dados da paciente (trilha de auditoria).</summary>
    [HttpGet("pacientes/{id:guid}/acessos")]
    public async Task<IActionResult> Acessos(Guid id, CancellationToken ct)
        => ToResponse(await _service.ListarAcessosAsync(id, ct));

    /// <summary>Exporta todos os dados da paciente (direito de acesso e portabilidade) — fica registrado na auditoria.</summary>
    [HttpGet("pacientes/{id:guid}/exportar")]
    public async Task<IActionResult> Exportar(Guid id, CancellationToken ct)
        => ToResponse(await _service.ExportarPacienteAsync(id, ct));
}
