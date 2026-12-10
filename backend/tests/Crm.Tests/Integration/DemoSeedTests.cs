using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Crm.Tests.Infra;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace Crm.Tests.Integration;

/// <summary>API com Seed:Demo ligado, num banco isolado próprio (não compartilha com os outros testes).</summary>
public class DemoWebApplicationFactory : CustomWebApplicationFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Seed:Procedimentos", "true");
        builder.UseSetting("Seed:Demo", "true");
    }
}

public class DemoSeedTests : IClassFixture<DemoWebApplicationFactory>
{
    private readonly DemoWebApplicationFactory _factory;
    private static readonly JsonSerializerOptions J = ApiHelpers.Json;

    public DemoSeedTests(DemoWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Demo_popula_fila_de_triagem_pacientes_e_agenda()
    {
        var admin = await _factory.ClientComoAsync(ApiHelpers.Admin);

        var fila = await admin.GetFromJsonAsync<JsonElement>("/api/triagem", J);
        fila.GetArrayLength().Should().Be(4, "3 recebidas + 1 em triagem");

        var pacientes = await admin.GetFromJsonAsync<JsonElement>("/api/pacientes", J);
        pacientes.GetArrayLength().Should().Be(17);

        var inicio = DateTime.UtcNow.AddDays(-8).ToString("O");
        var fim = DateTime.UtcNow.AddDays(8).ToString("O");
        var agenda = await admin.GetFromJsonAsync<JsonElement>($"/api/agenda?inicio={inicio}&fim={fim}", J);
        agenda.GetArrayLength().Should().Be(15);
    }

    [Fact]
    public async Task Demo_permite_login_da_segunda_profissional()
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new { email = "renata@clinica.local", senha = "Admin@123" });
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}

/// <summary>Seed:DemoRecriarAoIniciar: um segundo start apaga o que foi criado e recria a demo.</summary>
public class DemoRecriarTests
{
    [Fact]
    public async Task Reinicio_com_recriar_ligado_volta_ao_estado_inicial()
    {
        await using var factory = new DemoRecriarFactory();
        var admin = await factory.ClientComoAsync(ApiHelpers.Admin);
        var antes = (await admin.GetFromJsonAsync<JsonElement>("/api/pacientes", ApiHelpers.Json)).GetArrayLength();

        // Simula algo criado durante a apresentação…
        var resp = await admin.PostAsJsonAsync("/api/pacientes", new { nome = "Paciente da plateia", telefone = "(21) 90000-9999" });
        resp.IsSuccessStatusCode.Should().BeTrue(await resp.Content.ReadAsStringAsync());

        // …e um novo start (o seeder roda de novo sobre o mesmo banco).
        await Crm.Api.Common.DbSeeder.SeedAsync(factory.Services, factory.Configuracao);

        var depois = (await admin.GetFromJsonAsync<JsonElement>("/api/pacientes", ApiHelpers.Json)).GetArrayLength();
        depois.Should().Be(antes);
    }

    private sealed class DemoRecriarFactory : DemoWebApplicationFactory
    {
        public Microsoft.Extensions.Configuration.IConfiguration Configuracao =>
            (Microsoft.Extensions.Configuration.IConfiguration)Services.GetService(typeof(Microsoft.Extensions.Configuration.IConfiguration))!;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Seed:DemoRecriarAoIniciar", "true");
        }
    }
}

/// <summary>Alertas de contraindicação na triagem (#54, etapa A), usando os casos da demo.</summary>
public class AlertasTriagemTests : IClassFixture<DemoWebApplicationFactory>
{
    private readonly DemoWebApplicationFactory _factory;
    public AlertasTriagemTests(DemoWebApplicationFactory factory) => _factory = factory;

    private static JsonElement Item(JsonElement fila, string nome) =>
        fila.EnumerateArray().Single(i => i.GetProperty("pacienteNome").GetString() == nome);

    [Fact]
    public async Task Fila_mostra_contagem_para_profissional_e_esconde_da_recepcao()
    {
        var prof = await _factory.ClientComoAsync(ApiHelpers.Profissional);
        var fila = await prof.GetFromJsonAsync<JsonElement>("/api/triagem", ApiHelpers.Json);
        Item(fila, "Vitória Amaral Pacheco").GetProperty("qtdImpedimentos").GetInt32().Should().Be(1);
        Item(fila, "Tatiana Ribeiro Falcão").GetProperty("qtdAtencao").GetInt32().Should().Be(2);

        var recepcao = await _factory.ClientComoAsync(ApiHelpers.Recepcao);
        var filaRecepcao = await recepcao.GetFromJsonAsync<JsonElement>("/api/triagem", ApiHelpers.Json);
        Item(filaRecepcao, "Vitória Amaral Pacheco").GetProperty("qtdImpedimentos").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Detalhe_traz_alertas_e_motivo_sugerido_sem_recusar_sozinho()
    {
        var admin = await _factory.ClientComoAsync(ApiHelpers.Admin);
        var fila = await admin.GetFromJsonAsync<JsonElement>("/api/triagem", ApiHelpers.Json);
        var id = Item(fila, "Vitória Amaral Pacheco").GetProperty("id").GetGuid();

        var det = await admin.GetFromJsonAsync<JsonElement>($"/api/triagem/{id}", ApiHelpers.Json);
        det.GetProperty("status").GetString().Should().Be("Recebida", "o sistema só alerta, nunca recusa sozinho");
        det.GetProperty("alertas")[0].GetProperty("nivel").GetString().Should().Be("Impede");
        det.GetProperty("motivoRecusaSugerido").GetString().Should().Contain("14 semanas");
    }
}
