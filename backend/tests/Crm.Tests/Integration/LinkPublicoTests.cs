using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Crm.Tests.Infra;
using FluentAssertions;
using Xunit;

namespace Crm.Tests.Integration;

/// <summary>Link fixo da clínica (bio do Instagram / QR code), origem dos leads e painel de origens.</summary>
[Collection("Integração")]
public class LinkPublicoTests
{
    private readonly CustomWebApplicationFactory _factory;
    public LinkPublicoTests(CustomWebApplicationFactory factory) => _factory = factory;
    private static readonly JsonSerializerOptions J = ApiHelpers.Json;

    private static int _seed = 7;

    /// <summary>CPF válido e diferente a cada chamada (dígitos verificadores calculados).</summary>
    private static string NovoCpf()
    {
        var n = new int[11];
        var x = Interlocked.Add(ref _seed, 7919);
        for (var i = 0; i < 9; i++) { x = (x * 31 + 17) % 1_000_003; n[i] = x % 10; }
        for (var d = 9; d < 11; d++)
        {
            var soma = 0;
            for (var i = 0; i < d; i++) soma += n[i] * (d + 1 - i);
            var r = soma * 10 % 11;
            n[d] = r == 10 ? 0 : r;
        }
        return string.Concat(n);
    }

    private static object Payload(Guid procId, string cpf, string nome = "Lead Instagram", string? website = null) => new
    {
        procedimentoInteresseId = procId,
        procedimentoInteresseTexto = (string?)null,
        paciente = new { nome, cpf, telefone = "11977776666", dataNascimento = "1994-02-03", sexo = "F" },
        anamnese = new { peso = 60m, altura = 1.65m, motivoEstetico = "Vi no Instagram", aceiteDeclaracao = true, consentimentoDadosSaude = true, respostas = new { gestante = false } },
        website
    };

    private async Task<(HttpClient admin, Guid procId)> PrepararAsync(string codigo, bool ativo = true)
    {
        var admin = await _factory.ClientComoAsync(ApiHelpers.Admin);
        var put = await admin.PutAsJsonAsync("/api/clinica/link-publico", new { codigo, ativo });
        put.StatusCode.Should().Be(HttpStatusCode.OK);

        var proc = await admin.PostAsJsonAsync("/api/procedimentos",
            new { nome = $"Proc {codigo}", descricao = "t", categoria = "Facial", duracaoMinutos = 30, valorReferencia = 100m });
        var procId = (await proc.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("id").GetGuid();
        return (admin, procId);
    }

    [Fact]
    public async Task Link_fixo_cria_solicitacao_com_origem_e_aparece_no_painel()
    {
        var (admin, procId) = await PrepararAsync("essenza-teste");
        var publico = _factory.CreateClient();

        var abertura = await publico.GetFromJsonAsync<JsonElement>("/api/public/clinica/Essenza-Teste", J);
        abertura.GetProperty("valido").GetBoolean().Should().BeTrue();

        var post = await publico.PostAsJsonAsync("/api/public/clinica/essenza-teste?origem=Instagram-Bio", Payload(procId, NovoCpf()));
        post.StatusCode.Should().Be(HttpStatusCode.Created);
        var solId = (await post.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("solicitacaoId").GetGuid();

        var fila = await admin.GetFromJsonAsync<JsonElement>("/api/triagem", J);
        var item = fila.EnumerateArray().Single(s => s.GetProperty("id").GetGuid() == solId);
        item.GetProperty("origem").GetString().Should().Be("instagram-bio");
        item.GetProperty("viaLinkPublico").GetBoolean().Should().BeTrue();

        var painel = await admin.GetFromJsonAsync<JsonElement>("/api/relatorios/origens", J);
        var linha = painel.GetProperty("origens").EnumerateArray().Single(o => o.GetProperty("origem").GetString() == "instagram-bio");
        linha.GetProperty("total").GetInt32().Should().Be(1);
        linha.GetProperty("emAberto").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task Link_fixo_sem_origem_vira_direto_e_link_da_equipe_vira_equipe()
    {
        var (admin, procId) = await PrepararAsync("essenza-origens");
        var publico = _factory.CreateClient();

        var post = await publico.PostAsJsonAsync("/api/public/clinica/essenza-origens", Payload(procId, NovoCpf()));
        var solId = (await post.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("solicitacaoId").GetGuid();

        var link = await admin.PostAsJsonAsync("/api/anamnese/links", new { telefoneDestino = "11900000000", validadeHoras = 48 });
        var token = (await link.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("token").GetString();
        var post2 = await publico.PostAsJsonAsync($"/api/public/anamnese/{token}", Payload(procId, NovoCpf()));
        var solId2 = (await post2.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("solicitacaoId").GetGuid();

        var fila = (await admin.GetFromJsonAsync<JsonElement>("/api/triagem", J)).EnumerateArray().ToList();
        fila.Single(s => s.GetProperty("id").GetGuid() == solId).GetProperty("origem").GetString().Should().Be("direto");
        var daEquipe = fila.Single(s => s.GetProperty("id").GetGuid() == solId2);
        daEquipe.GetProperty("origem").GetString().Should().Be("equipe");
        daEquipe.GetProperty("viaLinkPublico").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Link_desligado_nao_abre_nem_recebe()
    {
        var (_, procId) = await PrepararAsync("essenza-off", ativo: false);
        var publico = _factory.CreateClient();

        var abertura = await publico.GetFromJsonAsync<JsonElement>("/api/public/clinica/essenza-off", J);
        abertura.GetProperty("valido").GetBoolean().Should().BeFalse();

        var post = await publico.PostAsJsonAsync("/api/public/clinica/essenza-off", Payload(procId, NovoCpf()));
        post.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Campo_isca_preenchido_finge_sucesso_e_nao_grava()
    {
        var (admin, procId) = await PrepararAsync("essenza-robo");
        var publico = _factory.CreateClient();
        var antes = (await admin.GetFromJsonAsync<JsonElement>("/api/triagem", J)).GetArrayLength();

        var post = await publico.PostAsJsonAsync("/api/public/clinica/essenza-robo",
            Payload(procId, NovoCpf(), website: "http://spam.example"));
        post.StatusCode.Should().Be(HttpStatusCode.Created);
        (await post.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("solicitacaoId").GetGuid().Should().Be(Guid.Empty);

        (await admin.GetFromJsonAsync<JsonElement>("/api/triagem", J)).GetArrayLength().Should().Be(antes);
    }

    [Fact]
    public async Task Mesmo_cpf_duas_vezes_no_link_fixo_nao_duplica_a_fila()
    {
        var (_, procId) = await PrepararAsync("essenza-dup");
        var publico = _factory.CreateClient();
        var cpf = NovoCpf();

        (await publico.PostAsJsonAsync("/api/public/clinica/essenza-dup", Payload(procId, cpf)))
            .StatusCode.Should().Be(HttpStatusCode.Created);
        (await publico.PostAsJsonAsync("/api/public/clinica/essenza-dup", Payload(procId, cpf)))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Link_fixo_nao_sobrescreve_nome_de_paciente_ja_cadastrada()
    {
        var (admin, procId) = await PrepararAsync("essenza-cpf");
        var publico = _factory.CreateClient();
        var cpf = NovoCpf();

        var primeira = await publico.PostAsJsonAsync("/api/public/clinica/essenza-cpf", Payload(procId, cpf, nome: "Nome Verdadeiro"));
        var pacienteId = (await primeira.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("pacienteId").GetGuid();

        // Fecha a primeira solicitação (senão a trava de duplicidade de 24 h responde antes).
        var solicitacoes = (await admin.GetFromJsonAsync<JsonElement>("/api/triagem", J)).EnumerateArray()
            .Where(s => s.GetProperty("pacienteId").GetGuid() == pacienteId).ToList();
        var solId = solicitacoes.Single().GetProperty("id").GetGuid();
        (await admin.PostAsJsonAsync($"/api/triagem/{solId}/recusar", new { motivo = "teste" })).EnsureSuccessStatusCode();

        // Pelo link aberto, outra pessoa com o mesmo CPF não pode trocar o nome cadastrado.
        var segunda = await publico.PostAsJsonAsync("/api/public/clinica/essenza-cpf", Payload(procId, cpf, nome: "Outro Nome"));
        segunda.StatusCode.Should().Be(HttpStatusCode.Created);

        var paciente = await admin.GetFromJsonAsync<JsonElement>($"/api/pacientes/{pacienteId}", J);
        paciente.GetProperty("nome").GetString().Should().Be("Nome Verdadeiro");
    }

    [Fact]
    public async Task So_admin_configura_e_codigo_invalido_e_recusado()
    {
        var admin = await _factory.ClientComoAsync(ApiHelpers.Admin);
        var recepcao = await _factory.ClientComoAsync(ApiHelpers.Recepcao);

        (await recepcao.PutAsJsonAsync("/api/clinica/link-publico", new { codigo = "qualquer", ativo = true }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await admin.PutAsJsonAsync("/api/clinica/link-publico", new { codigo = "Com Espaço!", ativo = true }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // A recepção pode ver e copiar o link.
        (await recepcao.GetAsync("/api/clinica/link-publico")).StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
