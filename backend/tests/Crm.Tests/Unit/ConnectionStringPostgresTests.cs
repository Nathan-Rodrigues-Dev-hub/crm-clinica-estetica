using Crm.Infrastructure.Persistence;
using FluentAssertions;
using Xunit;

namespace Crm.Tests.Unit;

public class ConnectionStringPostgresTests
{
    [Fact]
    public void Formato_npgsql_passa_intacto()
    {
        const string cs = "Host=db;Port=5432;Database=crm;Username=crm;Password=x";
        ConnectionStringPostgres.Normalizar(cs).Should().Be(cs);
    }

    [Fact]
    public void Url_postgres_vira_formato_npgsql()
    {
        ConnectionStringPostgres.Normalizar("postgresql://usr:p%40ss@ep-x.neon.tech/crm_demo?sslmode=require")
            .Should().Be("Host=ep-x.neon.tech;Port=5432;Database=crm_demo;Username=usr;Password=p@ss;SSL Mode=Require");
    }

    [Fact]
    public void Url_sem_sslmode_usa_prefer_e_porta_informada()
    {
        ConnectionStringPostgres.Normalizar("postgres://a:b@dpg-123-a:6543/banco")
            .Should().Be("Host=dpg-123-a;Port=6543;Database=banco;Username=a;Password=b;SSL Mode=Prefer");
    }
}
