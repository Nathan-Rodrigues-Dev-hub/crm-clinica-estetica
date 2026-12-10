namespace Crm.Application.Features.LinkPublico;

/// <summary>Link pronto para um canal (ex.: Instagram → …/c/essenza?origem=instagram).</summary>
public record LinkPorCanal(string Origem, string Rotulo, string Url);

public record LinkPublicoDto(string? Codigo, bool Ativo, string? Url, List<LinkPorCanal> Canais);

public record ConfigurarLinkPublicoRequest(string Codigo, bool Ativo);
