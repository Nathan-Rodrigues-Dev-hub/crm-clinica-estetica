using Crm.Application.Common;
using Crm.Application.Common.Interfaces;
using Crm.Application.Features.Anamnese;
using Crm.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Crm.Application.Features.Relatorios;

/// <summary>Painéis gerenciais sem dado clínico (contagens).</summary>
public class RelatorioService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IClock _clock;

    public RelatorioService(IAppDbContext db, ICurrentUser user, IClock clock)
    {
        _db = db;
        _user = user;
        _clock = clock;
    }

    /// <summary>
    /// Solicitações por origem no período (padrão: últimos 30 dias). Solicitações antigas, sem origem gravada,
    /// contam como "equipe" (antes do link fixo só existia o link enviado pela equipe).
    /// </summary>
    public async Task<Result<RelatorioOrigensDto>> OrigensAsync(DateTime? de, DateTime? ate, CancellationToken ct = default)
    {
        var fim = ParaUtc(ate) ?? _clock.UtcNow;
        var inicio = ParaUtc(de) ?? fim.AddDays(-30);
        if (inicio > fim) return Result.Falha<RelatorioOrigensDto>("O início do período deve ser antes do fim.");

        var linhas = await _db.Solicitacoes.AsNoTracking()
            .Where(s => s.ClinicaId == _user.ClinicaId && s.DataEnvio >= inicio && s.DataEnvio <= fim)
            .GroupBy(s => new { s.Origem, s.Status })
            .Select(g => new { g.Key.Origem, g.Key.Status, Qtd = g.Count() })
            .ToListAsync(ct);

        var origens = linhas
            .GroupBy(l => l.Origem ?? IntakeService.OrigemEquipe)
            .Select(g =>
            {
                int Soma(params StatusSolicitacao[] st) => g.Where(x => st.Contains(x.Status)).Sum(x => x.Qtd);
                var total = g.Sum(x => x.Qtd);
                var agendadas = Soma(StatusSolicitacao.Agendada);
                return new OrigemResumo(g.Key, total, agendadas, Soma(StatusSolicitacao.Recusada),
                    Soma(StatusSolicitacao.Recebida, StatusSolicitacao.EmTriagem),
                    total == 0 ? 0 : Math.Round(100m * agendadas / total, 1));
            })
            .OrderByDescending(o => o.Total).ThenBy(o => o.Origem)
            .ToList();

        return Result.Ok(new RelatorioOrigensDto(inicio, fim, origens.Sum(o => o.Total), origens.Sum(o => o.Agendadas), origens));
    }

    private static DateTime? ParaUtc(DateTime? dt) => dt switch
    {
        null => null,
        { Kind: DateTimeKind.Utc } d => d,
        { Kind: DateTimeKind.Local } d => d.ToUniversalTime(),
        { } d => DateTime.SpecifyKind(d, DateTimeKind.Utc)
    };
}
