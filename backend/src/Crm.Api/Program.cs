using Microsoft.AspNetCore.HttpOverrides;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Threading.RateLimiting;
using Crm.Api.Common;
using Crm.Application;
using Crm.Application.Common.Interfaces;
using Crm.Infrastructure;
using Crm.Infrastructure.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

// Mantém as claims do token como estão (ex.: "sub"), sem remapeamento automático.
JwtSecurityTokenHandler.DefaultMapInboundClaims = false;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(o =>
    {
        // Valida os requests com FluentValidation antes de chegar na action (400 ProblemDetails).
        o.Filters.Add<ValidationFilter>();
    })
    .AddJsonOptions(o =>
    {
        // Enums como string ("Admin", "Recebida"...) nas respostas/requests.
        o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();

// ---- Autenticação JWT ----
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

// ---- CORS ----
var origens = builder.Configuration.GetSection("Cors:Origens").Get<string[]>()
              ?? new[] { "http://localhost:5173" };
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(origens).AllowAnyHeader().AllowAnyMethod()));

// ---- Rate limiting (RNF08 — endpoint público de intake) ----
// Limite POR IP: com o link fixo na bio do Instagram, um limite global deixaria um único robô
// bloquear todas as clientes de verdade. O IP real vem do X-Forwarded-For posto pelo Caddy (abaixo).
var intakePorMinuto = builder.Configuration.GetValue("RateLimit:IntakePorMinuto", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("intake", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "sem-ip",
        _ => new FixedWindowRateLimiterOptions
        {
            Window = TimeSpan.FromMinutes(1),
            PermitLimit = intakePorMinuto,
            QueueLimit = 0
        }));
});

// A API só é exposta atrás do Caddy (docker-compose), que sobrescreve o X-Forwarded-For com o IP do cliente.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.ForwardLimit = 1;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});

// ---- Swagger com suporte a JWT ----
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "CRM Clínica de Estética — API", Version = "v1" });
    var scheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Cole apenas o token JWT (sem 'Bearer ').",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    c.AddSecurityDefinition("Bearer", scheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement { [scheme] = Array.Empty<string>() });
});

var app = builder.Build();

// Catch-all de exceções não tratadas → ProblemDetails + logging estruturado (deve ser o primeiro middleware).
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Imagem única (API + SPA, ver deploy/Dockerfile.single): se o build do frontend estiver em
// wwwroot, a própria API serve o site. No deploy com Caddy a pasta não existe e nada muda.
var servirSpa = app.Environment.WebRootPath is { } webRoot && File.Exists(Path.Combine(webRoot, "index.html"));
if (servirSpa)
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}
// Roteamento explícito DEPOIS dos estáticos: senão o fallback do SPA casa primeiro e
// /assets/*.js volta como index.html.
app.UseRouting();

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
if (servirSpa)
{
    // Rotas do React Router caem no index.html; /api/* inexistente continua 404.
    app.MapFallbackToFile("{*caminho:regex(^(?!api/).*$)}", "index.html");
}

// Aplica migrations e faz o seed inicial.
await DbSeeder.SeedAsync(app.Services, app.Configuration);

app.Run();

/// <summary>Exposto para testes de integração.</summary>
public partial class Program { }
