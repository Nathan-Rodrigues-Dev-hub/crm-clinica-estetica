using Crm.Api.Common;
using Crm.Application.Features.Anamnese;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Crm.Api.Controllers;

/// <summary>
/// Link fixo da clínica (sem login): bio do Instagram, QR code, anúncio.
/// Mesmo formulário do link da equipe; a origem vem de ?origem= na URL. Rate limited por IP.
/// </summary>
[ApiController]
[AllowAnonymous]
[EnableRateLimiting("intake")]
[Route("api/public/clinica")]
public class PublicClinicaController : ControllerBase
{
    private readonly IntakeService _service;

    public PublicClinicaController(IntakeService service) => _service = service;

    [HttpGet("{codigo}")]
    public async Task<IActionResult> Abrir(string codigo, CancellationToken ct)
        => this.ToHttp(await _service.AbrirPublicoAsync(codigo, ct));

    [HttpPost("{codigo}")]
    public async Task<IActionResult> Submeter(string codigo, [FromQuery] string? origem, [FromBody] IntakeRequest req, CancellationToken ct)
        => this.ToHttp(await _service.SubmeterPublicoAsync(codigo, origem, req, ct), StatusCodes.Status201Created);
}
