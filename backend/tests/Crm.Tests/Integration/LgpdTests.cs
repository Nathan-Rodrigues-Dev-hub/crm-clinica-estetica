using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Crm.Tests.Infra;
using FluentAssertions;
using Xunit;

namespace Crm.Tests.Integration;

/// <summary>LGPD: consentimento de dado de saúde, trilha de quem acessou, exportação e anonimização.</summary>
[Collection("Integração")]
public class LgpdTests
{
    private readonly CustomWebApplicationFactory _factory;
    public LgpdTests(CustomWebApplicationFactory factory) => _factory = factory;
    private static readonly JsonSerializerOptions J = ApiHelpers.Json;

    private static int _seed = 101;

    private static string NovoCpf()
    {
        var n = new int[11];
        var x = Interlocked.Add(ref _seed, 6007);
        for (var i = 0; i < 9; i++) { x = (x * 37 + 11) % 1_000_003; n[i] = x % 10; }
        for (var d = 9; d < 11; d++)
        {
            var soma = 0;
            for (var i = 0; i < d; i++) soma += n[i] * (d + 1 - i);
            var r = soma * 10 % 11;
            n[d] = r == 10 ? 0 : r;
        }
        return string.Concat(n);
    }

    private static object Payload(Guid procId, bool consentimento) => new
    {
        procedimentoInteresseId = procId,
        paciente = new { nome = "Paciente LGPD", cpf = NovoCpf(), telefone = "11955554444", sexo = "F" },
        anamnese = new { peso = 62m, altura = 1.60m, motivoEstetico = "Manchas", aceiteDeclaracao = true, consentimentoDadosSaude = consentimento },
    };

    private async Task<(HttpClient admin, Guid procId)> PrepararAsync()
    {
        var admin = await _factory.ClientComoAsync(ApiHelpers.Admin);
        (await admin.PutAsJsonAsync("/api/clinica/link-publico", new { codigo = "lgpd-teste", ativo = true }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        var proc = await admin.PostAsJsonAsync("/api/procedimentos",
            new { nome = "Proc LGPD", descricao = "t", categoria = "Facial", duracaoMinutos = 30, valorReferencia = 100m });
        var procId = (await proc.Content.ReadFromJsonAsync<JsonElement>(J)).GetProperty("id").GetGuid();
        return (admin, procId);
    }

    [Fact]
    public async Task Anamnese_sem_consentimento_de_dado_de_saude_e_recusada()
    {
        var (_, procId) = await PrepararAsync();
        var resp = await _factory.CreateClient().PostAsJsonAsync("/api/public/clinica/lgpd-teste", Payload(procId, consentimento: false));
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Acesso_fica_registrado_exportacao_traz_os_dados_e_so_admin_exporta()
    {
        var (admin, procId) = await PrepararAsync();
        var post = await _factory.CreateClient().PostAsJsonAsync("/api/public/clinica/lgpd-teste", Payload(procId, consentimento: true));
        post.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await post.Content.ReadFromJsonAsync<JsonElement>(J);
        var solId = body.GetProperty("solicitacaoId").GetGuid();
        var pacId = body.GetProperty("pacienteId").GetGuid();

        // Profissional abre a ficha na triagem -> fica na trilha.
        var prof = await _factory.ClientComoAsync(ApiHelpers.Profissional);
        var det = await prof.GetFromJsonAsync<JsonElement>($"/api/triagem/{solId}", J);
        det.GetProperty("anamnese").GetProperty("consentimentoDadosSaude").GetBoolean().Should().BeTrue();

        var acessos = await admin.GetFromJsonAsync<JsonElement>($"/api/lgpd/pacientes/{pacId}/acessos", J);
        acessos.EnumerateArray().Should().Contain(a =>
            a.GetProperty("acao").GetString() == "AcessoAnamnese" && a.GetProperty("usuario").GetString() != null);

        // Exportação: só Admin.
        var recepcao = await _factory.ClientComoAsync(ApiHelpers.Recepcao);
        (await recepcao.GetAsync($"/api/lgpd/pacientes/{pacId}/exportar")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var export = await admin.GetFromJsonAsync<JsonElement>($"/api/lgpd/pacientes/{pacId}/exportar", J);
        export.GetProperty("paciente").GetProperty("nome").GetString().Should().Be("Paciente LGPD");
        var anam = export.GetProperty("anamneses").EnumerateArray().Single();
        anam.GetProperty("consentimentoDadosSaude").GetBoolean().Should().BeTrue();
        anam.GetProperty("versaoTermo").GetString().Should().NotBeNullOrEmpty();
        export.GetProperty("solicitacoes").GetArrayLength().Should().Be(1);

        acessos = await admin.GetFromJsonAsync<JsonElement>($"/api/lgpd/pacientes/{pacId}/acessos", J);
        acessos.EnumerateArray().Should().Contain(a => a.GetProperty("acao").GetString() == "ExportacaoLGPD");

        // Anonimização apaga os dados pessoais.
        (await admin.PostAsJsonAsync($"/api/lgpd/pacientes/{pacId}/anonimizar", new { motivo = "Pedido da paciente" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        var pac = await admin.GetFromJsonAsync<JsonElement>($"/api/pacientes/{pacId}", J);
        pac.GetProperty("nome").GetString().Should().Be("[ANONIMIZADO]");
        pac.GetProperty("cpf").ValueKind.Should().Be(JsonValueKind.Null);
    }
}
