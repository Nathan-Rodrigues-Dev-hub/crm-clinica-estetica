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
