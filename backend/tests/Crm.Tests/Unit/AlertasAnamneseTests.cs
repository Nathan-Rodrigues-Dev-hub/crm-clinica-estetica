using Crm.Application.Features.Triagem;
using Crm.Domain.Entities;
using FluentAssertions;
using Xunit;

namespace Crm.Tests.Unit;

public class AlertasAnamneseTests
{
    private static Anamnese Com(Action<RespostasAnamnese> respostas, decimal? peso = null, decimal? altura = null)
    {
        var a = new Anamnese { Peso = peso, Altura = altura };
        respostas(a.Respostas);
        a.RecalcularImc();
        return a;
    }

    [Fact]
    public void Sem_respostas_de_risco_nao_gera_alerta()
    {
        AlertasAnamnese.Avaliar(Com(_ => { }), "Botox - Fullface").Should().BeEmpty();
    }

    [Fact]
    public void Gestante_impede_com_semanas_na_mensagem()
    {
        var alertas = AlertasAnamnese.Avaliar(Com(r => { r.Gestante = true; r.SemanasGestacao = 20; }), "Preenchimento - Lábios");
        alertas.Should().ContainSingle(a => a.Nivel == NivelAlerta.Impede && a.Mensagem.Contains("20 semanas"));
    }

    [Theory]
    [InlineData("Radiofrequência - rosto", NivelAlerta.Impede)]
    [InlineData("Preenchimento - Lábios", NivelAlerta.Atencao)]
    public void Marcapasso_depende_do_procedimento(string procedimento, NivelAlerta esperado)
    {
        AlertasAnamnese.Avaliar(Com(r => r.Marcapasso = true), procedimento)
            .Should().ContainSingle(a => a.Titulo == "Marcapasso").Which.Nivel.Should().Be(esperado);
    }

    [Fact]
    public void Ordena_por_gravidade_e_sugere_motivo_so_com_impedimentos()
    {
        var alertas = AlertasAnamnese.Avaliar(
            Com(r => { r.Tabagismo = true; r.PossuiAlergia = true; r.AlergiaDetalhe = "lidocaína"; r.Gestante = true; }),
            "Botox - terço superior");

        alertas.Select(a => a.Nivel).Should().BeInAscendingOrder();
        alertas.First().Nivel.Should().Be(NivelAlerta.Impede);
        alertas.Should().Contain(a => a.Mensagem.Contains("lidocaína"));
        AlertasAnamnese.MotivoRecusaSugerido(alertas).Should().StartWith("Gestante").And.NotContain("Fumante");
    }

    [Fact]
    public void Sem_impedimento_nao_sugere_motivo()
    {
        AlertasAnamnese.MotivoRecusaSugerido(AlertasAnamnese.Avaliar(Com(r => r.Tabagismo = true), null)).Should().BeNull();
    }

    [Fact]
    public void Imc_alto_e_informativo()
    {
        AlertasAnamnese.Avaliar(Com(_ => { }, peso: 110, altura: 1.60m), null)
            .Should().ContainSingle(a => a.Titulo == "IMC elevado" && a.Nivel == NivelAlerta.Informativo);
    }
}
