using Crm.Domain.Entities;

namespace Crm.Application.Features.Triagem;

/// <summary>Gravidade de um alerta de contraindicação (issue #54).</summary>
public enum NivelAlerta
{
    /// <summary>Contraindicação absoluta para o procedimento de interesse.</summary>
    Impede = 1,
    /// <summary>Avaliar antes de agendar.</summary>
    Atencao = 2,
    /// <summary>Só registro, para o profissional ter em vista.</summary>
    Informativo = 3
}

public record AlertaAnamnese(NivelAlerta Nivel, string Titulo, string Mensagem);

/// <summary>
/// Alertas de contraindicação calculados a partir da anamnese BASE (issue #54, primeira etapa).
/// O sistema só alerta: nunca recusa sozinho e a paciente nunca recebe um "não" automático.
/// A decisão continua do profissional na triagem.
///
/// Regras por procedimento (perguntas específicas, modelos editáveis, versão) ficam para a
/// segunda etapa da #54. Aqui, o procedimento só agrava o nível quando a relação é direta
/// (ex.: marcapasso + equipamento elétrico).
/// </summary>
public static class AlertasAnamnese
{
    // Procedimentos com corrente elétrica / energia (radiofrequência, laser, ultrassom…).
    private static readonly string[] UsaEnergia = { "radiofrequ", "laser", "ultrassom", "ultraformer", "luz pulsada", "eletro" };
    // Procedimentos injetáveis / invasivos.
    private static readonly string[] Injetavel = { "botox", "toxina", "preenchimento", "bioestimulador", "fios", "rinomodela", "bigode", "blefaroplastia" };

    public static IReadOnlyList<AlertaAnamnese> Avaliar(Domain.Entities.Anamnese anamnese, string? procedimento)
    {
        var r = anamnese.Respostas;
        var proc = (procedimento ?? string.Empty).ToLowerInvariant();
        var energia = UsaEnergia.Any(proc.Contains);
        var injetavel = Injetavel.Any(proc.Contains);
        var alertas = new List<AlertaAnamnese>();

        if (r.Gestante == true)
            alertas.Add(new(NivelAlerta.Impede, "Gestante",
                r.SemanasGestacao is { } sem
                    ? $"Gestante ({sem} semanas): procedimentos estéticos eletivos são contraindicados."
                    : "Gestante: procedimentos estéticos eletivos são contraindicados."));

        if (r.TumorLesaoPreCancerosa == true)
            alertas.Add(new(NivelAlerta.Impede, "Tumor ou lesão pré-cancerosa",
                "Relatou tumor ou lesão pré-cancerosa: exige liberação médica antes de qualquer procedimento."));

        if (r.Marcapasso == true)
            alertas.Add(energia
                ? new(NivelAlerta.Impede, "Marcapasso", "Marcapasso: equipamento com corrente elétrica/energia é contraindicado.")
                : new(NivelAlerta.Atencao, "Marcapasso", "Marcapasso: evitar equipamentos com corrente elétrica."));

        if (r.AlteracoesCardiacas == true)
            alertas.Add(new(NivelAlerta.Atencao, "Alterações cardíacas", "Relatou alteração cardíaca: avaliar e, se preciso, pedir liberação do cardiologista."));

        if (r.EpilepsiaConvulsoes == true)
            alertas.Add(new(energia ? NivelAlerta.Impede : NivelAlerta.Atencao, "Epilepsia / convulsões",
                energia ? "Epilepsia: estímulo elétrico/luminoso é contraindicado." : "Epilepsia ou convulsões: avaliar antes do procedimento."));

        if (r.PossuiAlergia == true)
            alertas.Add(new(NivelAlerta.Atencao, "Alergia",
                string.IsNullOrWhiteSpace(r.AlergiaDetalhe)
                    ? "Possui alergia (não especificou a quê): confirmar antes de usar anestésico ou ativos."
                    : $"Alergia a {r.AlergiaDetalhe.Trim()}: conferir os produtos e anestésicos do procedimento."));

        if (r.EmTratamentoMedico == true)
            alertas.Add(new(NivelAlerta.Atencao, "Em tratamento médico", "Está em tratamento médico: perguntar quais medicamentos usa (ex.: anticoagulante, isotretinoína)."));

        if (r.ProteseCorporalFacial == true)
            alertas.Add(new(injetavel || energia ? NivelAlerta.Atencao : NivelAlerta.Informativo, "Prótese",
                "Possui prótese corporal ou facial: confirmar a região antes de injetar ou aplicar energia."));

        if (r.ProblemasDePele == true)
            alertas.Add(new(NivelAlerta.Informativo, "Problemas de pele", "Relatou problemas de pele: avaliar a região no atendimento."));

        if (r.Tabagismo == true)
            alertas.Add(new(NivelAlerta.Informativo, "Tabagismo", "Fumante: cicatrização e duração do resultado podem ser menores."));

        if (anamnese.Imc is >= 35)
            alertas.Add(new(NivelAlerta.Informativo, "IMC elevado", $"IMC {anamnese.Imc:0.0}: considerar no planejamento do procedimento."));

        return alertas.OrderBy(a => a.Nivel).ToList();
    }

    /// <summary>Texto sugerido para o motivo da recusa, a partir dos alertas que impedem.</summary>
    public static string? MotivoRecusaSugerido(IEnumerable<AlertaAnamnese> alertas)
    {
        var impede = alertas.Where(a => a.Nivel == NivelAlerta.Impede).Select(a => a.Mensagem).ToList();
        return impede.Count == 0 ? null : string.Join(" ", impede);
    }
}
