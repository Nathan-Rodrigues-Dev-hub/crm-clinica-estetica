using Crm.Application.Common;
using Crm.Application.Common.Interfaces;
using Crm.Domain.Entities;
using Crm.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using DomainAnamnese = Crm.Domain.Entities.Anamnese;

namespace Crm.Application.Features.Anamnese;

/// <summary>Fluxo público (sem login): abrir o link e submeter o preenchimento (intake).</summary>
public class IntakeService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;

    public IntakeService(IAppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    /// <summary>Passo 1 — abre o link e devolve o catálogo para escolher o procedimento de interesse.</summary>
    public async Task<Result<AberturaLinkDto>> AbrirAsync(string token, CancellationToken ct = default)
    {
        var link = await _db.AnamneseLinks.AsNoTracking().FirstOrDefaultAsync(l => l.Token == token, ct);
        if (link is null)
            return Result.Ok(new AberturaLinkDto(false, "Link inválido.", new()));
        if (!link.EstaValido(_clock.UtcNow))
            return Result.Ok(new AberturaLinkDto(false, "Link expirado ou já utilizado.", new()));

        var procedimentos = await _db.Procedimentos.AsNoTracking()
            .Where(p => p.ClinicaId == link.ClinicaId && p.Ativo)
            .OrderBy(p => p.Nome)
            .Select(p => new ProcedimentoResumo(p.Id, p.Nome, p.Categoria, p.DuracaoMinutos))
            .ToListAsync(ct);

        return Result.Ok(new AberturaLinkDto(true, null, procedimentos));
    }

    /// <summary>Passo 2 — grava dados + anamnese, calcula IMC, abre a solicitação e queima o token.</summary>
    public async Task<Result<IntakeResultado>> SubmeterAsync(string token, IntakeRequest req, CancellationToken ct = default)
    {
        var link = await _db.AnamneseLinks.FirstOrDefaultAsync(l => l.Token == token, ct);
        if (link is null)
            return Result.Falha<IntakeResultado>("Link inválido.", ErrorType.NotFound);
        if (!link.EstaValido(_clock.UtcNow))
            return Result.Falha<IntakeResultado>("Link expirado ou já utilizado.", ErrorType.Conflict);

        if (EhRobo(req)) return Result.Ok(RespostaRobo());

        var resultado = await RegistrarAsync(link.ClinicaId, link.PacienteId, req,
            origem: OrigemEquipe, viaLinkPublico: false, ct);
        if (!resultado.Sucesso) return resultado;

        // Queima o token (uso único) e vincula ao paciente.
        link.Usado = true;
        link.UsadoEm = _clock.UtcNow;
        link.PacienteId = resultado.Valor!.PacienteId;
        await _db.SaveChangesAsync(ct);

        return resultado;
    }

    // ------------------------------------------------------------------ link fixo da clínica

    /// <summary>Link fixo (bio do Instagram, QR code, anúncio) — abre o catálogo da clínica pelo código.</summary>
    public async Task<Result<AberturaLinkDto>> AbrirPublicoAsync(string codigo, CancellationToken ct = default)
    {
        var clinica = await BuscarClinicaPublicaAsync(codigo, ct);
        if (clinica is null)
            return Result.Ok(new AberturaLinkDto(false, "Link indisponível. Fale com a clínica.", new()));

        var procedimentos = await _db.Procedimentos.AsNoTracking()
            .Where(p => p.ClinicaId == clinica.Id && p.Ativo)
            .OrderBy(p => p.Nome)
            .Select(p => new ProcedimentoResumo(p.Id, p.Nome, p.Categoria, p.DuracaoMinutos))
            .ToListAsync(ct);

        return Result.Ok(new AberturaLinkDto(true, null, procedimentos));
    }

    /// <summary>
    /// Envio pelo link fixo. Diferenças para o link da equipe: não há token para queimar, a origem vem da URL,
    /// a solicitação fica marcada como "via link público" e dados de paciente já cadastrada NÃO são sobrescritos
    /// (qualquer pessoa pode abrir o link e digitar o CPF de outra).
    /// </summary>
    public async Task<Result<IntakeResultado>> SubmeterPublicoAsync(string codigo, string? origem, IntakeRequest req, CancellationToken ct = default)
    {
        var clinica = await BuscarClinicaPublicaAsync(codigo, ct);
        if (clinica is null)
            return Result.Falha<IntakeResultado>("Link indisponível. Fale com a clínica.", ErrorType.NotFound);

        if (EhRobo(req)) return Result.Ok(RespostaRobo());

        // Evita duplicar a fila: mesma pessoa (CPF) já tem solicitação aberta pelo link fixo nas últimas 24 h.
        var cpf = Cpf.Normalizar(req.Paciente?.Cpf);
        if (cpf is not null)
        {
            var desde = _clock.UtcNow.AddHours(-24);
            var jaAberta = await _db.Solicitacoes.AnyAsync(s =>
                s.ClinicaId == clinica.Id && s.ViaLinkPublico && s.DataEnvio >= desde &&
                (s.Status == StatusSolicitacao.Recebida || s.Status == StatusSolicitacao.EmTriagem) &&
                s.Paciente!.Cpf == cpf, ct);
            if (jaAberta)
                return Result.Falha<IntakeResultado>(
                    "Já recebemos uma solicitação sua. A clínica entrará em contato em breve.", ErrorType.Conflict);
        }

        return await RegistrarAsync(clinica.Id, pacienteVinculadoId: null, req,
            origem: NormalizarOrigem(origem), viaLinkPublico: true, ct);
    }

    /// <summary>
    /// Normaliza o ?origem= da URL: minúsculas, só letras/números/-/_, até 40 caracteres.
    /// Vazio ou inválido vira "direto" (link fixo sem origem marcada).
    /// </summary>
    public static string NormalizarOrigem(string? origem)
    {
        if (string.IsNullOrWhiteSpace(origem)) return OrigemDireto;
        var limpa = new string(origem.Trim().ToLowerInvariant()
            .Where(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-' or '_')
            .Take(40).ToArray());
        return limpa.Length == 0 ? OrigemDireto : limpa;
    }

    public const string OrigemEquipe = "equipe";
    public const string OrigemDireto = "direto";

    private Task<Clinica?> BuscarClinicaPublicaAsync(string codigo, CancellationToken ct)
    {
        var c = (codigo ?? string.Empty).Trim().ToLowerInvariant();
        return _db.Clinicas.AsNoTracking().FirstOrDefaultAsync(x => x.CodigoPublico == c && x.LinkPublicoAtivo, ct);
    }

    /// <summary>Campo-isca: invisível para pessoas, robôs de formulário costumam preencher.</summary>
    private static bool EhRobo(IntakeRequest req) => !string.IsNullOrWhiteSpace(req.Website);

    /// <summary>Resposta neutra para o robô não perceber que foi descartado. Nada é gravado.</summary>
    private static IntakeResultado RespostaRobo() => new(Guid.Empty, Guid.Empty, null,
        "Recebemos seus dados. Em breve a clínica entrará em contato para confirmar o atendimento.");

    // ------------------------------------------------------------------ núcleo comum

    private async Task<Result<IntakeResultado>> RegistrarAsync(
        Guid clinicaId, Guid? pacienteVinculadoId, IntakeRequest req, string origem, bool viaLinkPublico, CancellationToken ct)
    {
        if (req.Paciente is null || string.IsNullOrWhiteSpace(req.Paciente.Nome))
            return Result.Falha<IntakeResultado>("Informe o nome do paciente.");
        if (req.Anamnese is null || !req.Anamnese.AceiteDeclaracao)
            return Result.Falha<IntakeResultado>("É necessário aceitar a declaração de veracidade.");
        if (!req.Anamnese.ConsentimentoDadosSaude)
            return Result.Falha<IntakeResultado>("É necessário autorizar o uso dos seus dados de saúde (LGPD).");
        if (req.ProcedimentoInteresseId is null && string.IsNullOrWhiteSpace(req.ProcedimentoInteresseTexto))
            return Result.Falha<IntakeResultado>("Informe o procedimento de interesse.");

        // Valida o procedimento de interesse (quando escolhido do catálogo).
        if (req.ProcedimentoInteresseId is { } procId)
        {
            var existe = await _db.Procedimentos.AnyAsync(p => p.Id == procId && p.ClinicaId == clinicaId && p.Ativo, ct);
            if (!existe) return Result.Falha<IntakeResultado>("Procedimento de interesse inválido.");
        }

        var cpf = Cpf.Normalizar(req.Paciente.Cpf);
        if (cpf is not null && !Cpf.Valido(cpf))
            return Result.Falha<IntakeResultado>("CPF inválido (verifique os dígitos).");

        // Resolve o paciente: link já vinculado > CPF existente > novo (auto-cadastro).
        Paciente? paciente = null;
        if (pacienteVinculadoId is { } pid)
            paciente = await _db.Pacientes.FirstOrDefaultAsync(p => p.Id == pid, ct);
        if (paciente is null && cpf is not null)
            paciente = await _db.Pacientes.FirstOrDefaultAsync(p => p.ClinicaId == clinicaId && p.Cpf == cpf, ct);

        var p = req.Paciente;
        if (paciente is null)
        {
            paciente = new Paciente
            {
                ClinicaId = clinicaId,
                Nome = p.Nome.Trim(),
                Cpf = cpf,
                CpfPendente = cpf is null,
                Telefone = p.Telefone?.Trim(),
                DataNascimento = p.DataNascimento,
                Sexo = p.Sexo,
                Endereco = p.Endereco,
                RedeSocial = p.RedeSocial,
                Origem = OrigemPaciente.AutoCadastroLink
            };
            _db.Pacientes.Add(paciente);
        }
        else if (viaLinkPublico)
        {
            // Link aberto: só completa o que está vazio, nunca troca nome/telefone de quem já é paciente.
            paciente.Telefone ??= p.Telefone?.Trim();
            paciente.DataNascimento ??= p.DataNascimento;
            paciente.Sexo ??= p.Sexo;
            paciente.Endereco ??= p.Endereco;
            paciente.RedeSocial ??= p.RedeSocial;
            paciente.AtualizadoEm = _clock.UtcNow;
        }
        else
        {
            // Atualiza dados informados no preenchimento.
            paciente.Nome = p.Nome.Trim();
            if (cpf is not null) { paciente.Cpf = cpf; paciente.CpfPendente = false; }
            paciente.Telefone = p.Telefone?.Trim() ?? paciente.Telefone;
            paciente.DataNascimento = p.DataNascimento ?? paciente.DataNascimento;
            paciente.Sexo = p.Sexo ?? paciente.Sexo;
            paciente.Endereco = p.Endereco ?? paciente.Endereco;
            paciente.RedeSocial = p.RedeSocial ?? paciente.RedeSocial;
            paciente.AtualizadoEm = _clock.UtcNow;
        }

        var anamnese = new DomainAnamnese
        {
            ClinicaId = clinicaId,
            PacienteId = paciente.Id,
            DataPreenchimento = _clock.UtcNow,
            Peso = req.Anamnese.Peso,
            Altura = req.Anamnese.Altura,
            MotivoEstetico = req.Anamnese.MotivoEstetico,
            AceiteDeclaracao = true,
            DataHoraAceite = _clock.UtcNow,
            ConsentimentoDadosSaude = true,
            DataHoraConsentimento = _clock.UtcNow,
            VersaoTermo = TermoLgpd.VersaoAtual,
            Respostas = req.Anamnese.Respostas ?? new RespostasAnamnese()
        };
        anamnese.RecalcularImc();
        _db.Anamneses.Add(anamnese);

        var solicitacao = new SolicitacaoAtendimento
        {
            ClinicaId = clinicaId,
            PacienteId = paciente.Id,
            AnamneseId = anamnese.Id,
            ProcedimentoInteresseId = req.ProcedimentoInteresseId,
            ProcedimentoInteresseTexto = req.ProcedimentoInteresseTexto?.Trim(),
            DataEnvio = _clock.UtcNow,
            Status = StatusSolicitacao.Recebida,
            Origem = origem,
            ViaLinkPublico = viaLinkPublico
        };
        _db.Solicitacoes.Add(solicitacao);

        await _db.SaveChangesAsync(ct);

        return Result.Ok(new IntakeResultado(
            solicitacao.Id, paciente.Id, anamnese.Imc,
            "Recebemos seus dados. Em breve a clínica entrará em contato para confirmar o atendimento."));
    }
}
