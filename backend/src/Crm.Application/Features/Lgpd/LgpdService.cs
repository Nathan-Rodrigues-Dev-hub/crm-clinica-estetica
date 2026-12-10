using Crm.Application.Common;
using Crm.Application.Common.Interfaces;
using Crm.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Crm.Application.Features.Lgpd;

/// <summary>Direito ao esquecimento (LGPD): anonimiza os dados pessoais do paciente e remove mídias.</summary>
public class LgpdService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IFileStorage _storage;
    private readonly IAuditLogger _audit;
    private readonly IClock _clock;

    public LgpdService(IAppDbContext db, ICurrentUser user, IFileStorage storage, IAuditLogger audit, IClock clock)
    {
        _db = db;
        _user = user;
        _storage = storage;
        _audit = audit;
        _clock = clock;
    }

    public async Task<Result<AnonimizacaoResultado>> AnonimizarPacienteAsync(Guid pacienteId, AnonimizarRequest req, CancellationToken ct = default)
    {
        var paciente = await _db.Pacientes.FirstOrDefaultAsync(p => p.Id == pacienteId && p.ClinicaId == _user.ClinicaId, ct);
        if (paciente is null) return Result.Falha<AnonimizacaoResultado>("Paciente não encontrado.", ErrorType.NotFound);

        // Remove mídias (fotos são dados identificáveis) do storage e do banco.
        var midias = await _db.Midias.Where(m => m.PacienteId == pacienteId).ToListAsync(ct);
        foreach (var m in midias)
            await _storage.RemoverAsync(m.ChaveArmazenamento, ct);
        _db.Midias.RemoveRange(midias);

        // Limpa texto livre identificável das anamneses (mantém dados clínicos agregados).
        var anamneses = await _db.Anamneses.Where(a => a.PacienteId == pacienteId).ToListAsync(ct);
        foreach (var a in anamneses)
        {
            a.MotivoEstetico = null;
            a.PressaoArterial = null;
        }

        // Anonimiza os dados pessoais do paciente.
        paciente.Nome = "[ANONIMIZADO]";
        paciente.Cpf = null;
        paciente.CpfPendente = true;
        paciente.Telefone = null;
        paciente.Endereco = null;
        paciente.RedeSocial = null;
        paciente.Sexo = null;
        paciente.DataNascimento = null;
        paciente.AtualizadoEm = _clock.UtcNow;

        await _db.SaveChangesAsync(ct);

        await _audit.RegistrarAsync(
            acao: AcoesAuditoria.AnonimizacaoLGPD,
            entidadeTipo: nameof(Paciente),
            entidadeId: pacienteId,
            detalhe: req.Motivo,
            ct: ct);

        return Result.Ok(new AnonimizacaoResultado(pacienteId, midias.Count, anamneses.Count, _clock.UtcNow));
    }

    /// <summary>Histórico de acessos e alterações nos dados da paciente (RF36), mais recente primeiro.</summary>
    public async Task<Result<List<AcessoPacienteDto>>> ListarAcessosAsync(Guid pacienteId, CancellationToken ct = default)
    {
        var existe = await _db.Pacientes.AsNoTracking().AnyAsync(p => p.Id == pacienteId && p.ClinicaId == _user.ClinicaId, ct);
        if (!existe) return Result.Falha<List<AcessoPacienteDto>>("Paciente não encontrado.", ErrorType.NotFound);

        var itens = await (
            from l in _db.LogsAuditoria.AsNoTracking()
            where l.ClinicaId == _user.ClinicaId && l.EntidadeTipo == nameof(Paciente) && l.EntidadeId == pacienteId
            join u in _db.Usuarios.AsNoTracking() on l.UsuarioId equals u.Id into us
            from u in us.DefaultIfEmpty()
            orderby l.DataHora descending
            select new AcessoPacienteDto(l.DataHora, l.Acao, u != null ? u.Nome : null, l.Detalhe))
            .Take(200)
            .ToListAsync(ct);

        return Result.Ok(itens);
    }

    /// <summary>Exporta tudo o que a clínica guarda da paciente, em formato legível (direito de acesso e portabilidade).</summary>
    public async Task<Result<ExportacaoPaciente>> ExportarPacienteAsync(Guid pacienteId, CancellationToken ct = default)
    {
        var p = await _db.Pacientes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == pacienteId && x.ClinicaId == _user.ClinicaId, ct);
        if (p is null) return Result.Falha<ExportacaoPaciente>("Paciente não encontrado.", ErrorType.NotFound);

        var anamneses = await _db.Anamneses.AsNoTracking()
            .Where(a => a.PacienteId == pacienteId && a.ClinicaId == _user.ClinicaId)
            .OrderBy(a => a.DataPreenchimento)
            .ToListAsync(ct);

        var solicitacoes = await _db.Solicitacoes.AsNoTracking()
            .Where(s => s.PacienteId == pacienteId && s.ClinicaId == _user.ClinicaId)
            .OrderBy(s => s.DataEnvio)
            .Select(s => new ExportSolicitacao(s.DataEnvio,
                s.ProcedimentoInteresse != null ? s.ProcedimentoInteresse.Nome : (s.ProcedimentoInteresseTexto ?? "—"),
                s.Status.ToString(), s.Origem, s.MotivoRecusa))
            .ToListAsync(ct);

        var agendamentos = await _db.Agendamentos.AsNoTracking()
            .Where(a => a.PacienteId == pacienteId && a.ClinicaId == _user.ClinicaId)
            .OrderBy(a => a.Inicio)
            .Select(a => new ExportAgendamento(a.Inicio, a.Fim, a.Procedimento!.Nome, a.UsuarioProfissional!.Nome,
                a.Status.ToString(), a.ValorCobrado))
            .ToListAsync(ct);

        var fotos = await _db.Midias.AsNoTracking()
            .Where(m => m.PacienteId == pacienteId && m.ClinicaId == _user.ClinicaId)
            .OrderBy(m => m.Data)
            .Select(m => new ExportMidia(m.Data, m.NomeArquivo, m.Etiqueta.ToString(), m.ConsentimentoClinico, m.ConsentimentoPublico))
            .ToListAsync(ct);

        var geradoPor = await _db.Usuarios.AsNoTracking()
            .Where(u => u.Id == _user.UsuarioId).Select(u => u.Nome).FirstOrDefaultAsync(ct) ?? "—";

        var export = new ExportacaoPaciente(
            _clock.UtcNow, geradoPor,
            new ExportPacienteDados(p.Id, p.Nome, p.Cpf, p.Telefone, p.DataNascimento, p.Sexo, p.Endereco, p.RedeSocial,
                p.Origem.ToString(), p.CriadoEm),
            anamneses.Select(a => new ExportAnamnese(a.DataPreenchimento, a.Peso, a.Altura, a.Imc, a.PressaoArterial,
                a.MotivoEstetico, a.AceiteDeclaracao, a.DataHoraAceite, a.ConsentimentoDadosSaude, a.DataHoraConsentimento,
                a.VersaoTermo, a.Respostas)).ToList(),
            solicitacoes, agendamentos, fotos);

        await _audit.RegistrarAsync(AcoesAuditoria.ExportacaoLGPD, nameof(Paciente), pacienteId, null, ct);

        return Result.Ok(export);
    }
}
