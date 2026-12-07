using Crm.Api.Common;
using Crm.Application.Features.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crm.Api.Controllers;

/// <summary>Painéis com contagens (sem dado clínico).</summary>
[Authorize(Roles = Roles.Interno)]
public class RelatoriosController : ApiControllerBase
{
    private readonly RelatorioService _service;

    public RelatoriosController(RelatorioService service) => _service = service;

    /// <summary>De onde vêm as solicitações (Instagram, anúncio, QR code, equipe…) e quantas viraram agendamento.</summary>
    [HttpGet("origens")]
    public async Task<IActionResult> Origens([FromQuery] DateTime? de, [FromQuery] DateTime? ate, CancellationToken ct)
        => ToResponse(await _service.OrigensAsync(de, ate, ct));
}
