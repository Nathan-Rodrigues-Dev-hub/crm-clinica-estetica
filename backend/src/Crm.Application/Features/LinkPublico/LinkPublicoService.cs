using System.Text.RegularExpressions;
using Crm.Application.Common;
using Crm.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Crm.Application.Features.LinkPublico;

/// <summary>Link fixo da clínica (bio do Instagram, QR code, anúncio): consulta e configuração.</summary>
public partial class LinkPublicoService
{
    /// <summary>Canais sugeridos na tela; a clínica pode usar qualquer outro ?origem= na URL.</summary>
    public static readonly (string Origem, string Rotulo)[] CanaisPadrao =
    {
        ("instagram", "Bio do Instagram"),
        ("anuncio", "Anúncio pago"),
        ("qrcode", "QR code (balcão, cartaz)"),
        ("whatsapp", "Status / perfil do WhatsApp"),
    };

    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IConfiguration _config;
    private readonly IAuditLogger _audit;

    public LinkPublicoService(IAppDbContext db, ICurrentUser user, IConfiguration config, IAuditLogger audit)
    {
        _db = db;
        _user = user;
        _config = config;
        _audit = audit;
    }

    public async Task<Result<LinkPublicoDto>> ObterAsync(CancellationToken ct = default)
    {
        var c = await _db.Clinicas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == _user.ClinicaId, ct);
        if (c is null) return Result.Falha<LinkPublicoDto>("Clínica não encontrada.", ErrorType.NotFound);
        return Result.Ok(Montar(c.CodigoPublico, c.LinkPublicoAtivo));
    }

    public async Task<Result<LinkPublicoDto>> ConfigurarAsync(ConfigurarLinkPublicoRequest req, CancellationToken ct = default)
    {
        var codigo = (req.Codigo ?? string.Empty).Trim().ToLowerInvariant();
        if (!CodigoValido().IsMatch(codigo))
            return Result.Falha<LinkPublicoDto>(
                "Código inválido: use de 3 a 40 letras minúsculas, números ou hífen, começando e terminando com letra ou número.");

        var c = await _db.Clinicas.FirstOrDefaultAsync(x => x.Id == _user.ClinicaId, ct);
        if (c is null) return Result.Falha<LinkPublicoDto>("Clínica não encontrada.", ErrorType.NotFound);

        var emUso = await _db.Clinicas.AnyAsync(x => x.CodigoPublico == codigo && x.Id != c.Id, ct);
        if (emUso) return Result.Falha<LinkPublicoDto>("Esse código já está em uso. Escolha outro.", ErrorType.Conflict);

        c.CodigoPublico = codigo;
        c.LinkPublicoAtivo = req.Ativo;
        await _db.SaveChangesAsync(ct);
        await _audit.RegistrarAsync("ConfigurarLinkPublico", "Clinica", c.Id, $"codigo={codigo}; ativo={req.Ativo}", ct);

        return Result.Ok(Montar(c.CodigoPublico, c.LinkPublicoAtivo));
    }

    private LinkPublicoDto Montar(string? codigo, bool ativo)
    {
        if (string.IsNullOrEmpty(codigo)) return new LinkPublicoDto(null, false, null, new());
        var baseUrl = _config["PublicApp:AnamneseUrlBase"]?.TrimEnd('/') ?? "http://localhost:5173/anamnese";
        var url = $"{baseUrl}/c/{codigo}";
        var canais = CanaisPadrao.Select(x => new LinkPorCanal(x.Origem, x.Rotulo, $"{url}?origem={x.Origem}")).ToList();
        return new LinkPublicoDto(codigo, ativo, url, canais);
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{1,38}[a-z0-9]$")]
    private static partial Regex CodigoValido();
}
