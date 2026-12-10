namespace Crm.Infrastructure.Persistence;

/// <summary>
/// Aceita a connection string tanto no formato do Npgsql ("Host=...;Database=...") quanto no
/// formato URL que os provedores gerenciados entregam (Render, Neon, Heroku…):
/// <c>postgres://usuario:senha@host:5432/banco?sslmode=require</c>.
/// </summary>
public static class ConnectionStringPostgres
{
    public static string Normalizar(string connectionString)
    {
        if (!connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            return connectionString;

        var uri = new Uri(connectionString);
        var credenciais = uri.UserInfo.Split(':', 2);
        var parametros = System.Web.HttpUtility.ParseQueryString(uri.Query);

        var sslMode = parametros["sslmode"] switch
        {
            null or "" => "Prefer",
            "require" => "Require",
            "disable" => "Disable",
            "verify-full" => "VerifyFull",
            "verify-ca" => "VerifyCA",
            "allow" => "Allow",
            _ => "Prefer"
        };

        return string.Join(';',
            $"Host={uri.Host}",
            $"Port={(uri.Port > 0 ? uri.Port : 5432)}",
            $"Database={Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'))}",
            $"Username={Uri.UnescapeDataString(credenciais[0])}",
            $"Password={(credenciais.Length > 1 ? Uri.UnescapeDataString(credenciais[1]) : "")}",
            $"SSL Mode={sslMode}");
    }
}
