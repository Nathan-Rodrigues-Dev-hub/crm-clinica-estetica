using Crm.Api.Common;
using Crm.Application.Features.LinkPublico;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crm.Api.Controllers;

[Authorize(Roles = Roles.Interno)]
public class ClinicaController : ApiControllerBase
{
    private readonly LinkPublicoService _service;

    public ClinicaController(LinkPublicoService service) => _service = service;

    /// <summary>Link fixo da clínica e os links prontos por canal (qualquer pessoa da equipe pode copiar).</summary>
    [HttpGet("link-publico")]
    public async Task<IActionResult> ObterLinkPublico(CancellationToken ct)
        => ToResponse(await _service.ObterAsync(ct));

    /// <summary>Define o código e liga/desliga o link fixo (só Admin).</summary>
    [Authorize(Roles = Roles.AdminOuSuperAdmin)]
    [HttpPut("link-publico")]
    public async Task<IActionResult> ConfigurarLinkPublico([FromBody] ConfigurarLinkPublicoRequest req, CancellationToken ct)
        => ToResponse(await _service.ConfigurarAsync(req, ct));
}
