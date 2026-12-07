namespace Crm.Application.Features.Lgpd;

public record AnonimizarRequest(string? Motivo);

public record AnonimizacaoResultado(
    Guid PacienteId, int MidiasRemovidas, int AnamnesesAfetadas, DateTime Quando);

/// <summary>Uma linha do histórico de quem acessou ou mexeu nos dados da paciente.</summary>
public record AcessoPacienteDto(DateTime DataHora, string Acao, string? Usuario, string? Detalhe);

// ---- Exportação (LGPD art. 18, II e V: acesso e portabilidade) ----
public record ExportacaoPaciente(
    DateTime GeradoEm, string GeradoPor, ExportPacienteDados Paciente,
    List<ExportAnamnese> Anamneses, List<ExportSolicitacao> Solicitacoes,
    List<ExportAgendamento> Agendamentos, List<ExportMidia> Fotos);

public record ExportPacienteDados(
    Guid Id, string Nome, string? Cpf, string? Telefone, DateOnly? DataNascimento,
    string? Sexo, string? Endereco, string? RedeSocial, string Origem, DateTime CadastradoEm);

public record ExportAnamnese(
    DateTime DataPreenchimento, decimal? Peso, decimal? Altura, decimal? Imc, string? PressaoArterial,
    string? MotivoEstetico, bool AceiteDeclaracao, DateTime? DataHoraAceite,
    bool ConsentimentoDadosSaude, DateTime? DataHoraConsentimento, string? VersaoTermo,
    Crm.Domain.Entities.RespostasAnamnese Respostas);

public record ExportSolicitacao(DateTime DataEnvio, string Procedimento, string Status, string? Origem, string? MotivoRecusa);

public record ExportAgendamento(DateTime Inicio, DateTime Fim, string Procedimento, string Profissional, string Status, decimal? ValorCobrado);

public record ExportMidia(DateTime Data, string NomeArquivo, string Etiqueta, bool ConsentimentoClinico, bool ConsentimentoPublico);
