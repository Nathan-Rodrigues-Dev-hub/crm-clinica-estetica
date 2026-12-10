namespace Crm.Application.Features.Relatorios;

/// <summary>Uma linha do painel: quantas solicitações vieram de um canal e no que deram.</summary>
public record OrigemResumo(string Origem, int Total, int Agendadas, int Recusadas, int EmAberto, decimal TaxaAgendamento);

public record RelatorioOrigensDto(DateTime De, DateTime Ate, int Total, int Agendadas, List<OrigemResumo> Origens);
