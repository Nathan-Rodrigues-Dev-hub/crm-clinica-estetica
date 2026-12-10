using Crm.Application.Common.Interfaces;
using Crm.Domain.Entities;
using Crm.Domain.Enums;
using Crm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crm.Api.Common;

public static class DbSeeder
{
    /// <summary>Aplica migrations e cria clínica + usuários de teste (um por papel) se não existirem.</summary>
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        await db.Database.MigrateAsync();

        // Demo hospedada em plano gratuito (sem shell para rodar demo-reset.sh): recria os dados
        // fictícios a cada start, para a agenda estar sempre na semana atual. Exige Seed:Demo
        // E Seed:DemoRecriarAoIniciar — as duas juntas nunca devem existir num stack de produção.
        if (config.GetValue<bool?>("Seed:Demo") == true && config.GetValue<bool?>("Seed:DemoRecriarAoIniciar") == true)
            await DemoSeeder.ApagarTudoAsync(db);

        var clinica = await db.Clinicas.FirstOrDefaultAsync();
        if (clinica is null)
        {
            clinica = new Clinica
            {
                Nome = config["Seed:ClinicaNome"] ?? "Clínica (MVP)",
                LimiteProfissionais = config.GetValue<int?>("Seed:LimiteProfissionais") ?? 5
            };
            db.Clinicas.Add(clinica);
            await db.SaveChangesAsync();
        }

        if (!await db.Usuarios.AnyAsync())
        {
            var senha = config["Seed:AdminSenha"] ?? "Admin@123";
            var hash = hasher.Hash(senha);

            db.Usuarios.AddRange(
                new Usuario
                {
                    ClinicaId = clinica.Id,
                    Nome = config["Seed:AdminNome"] ?? "Administrador",
                    Email = (config["Seed:AdminEmail"] ?? "admin@clinica.local").ToLowerInvariant(),
                    SenhaHash = hash,
                    Papel = Papel.Admin
                },
                new Usuario
                {
                    ClinicaId = clinica.Id,
                    Nome = "Profissional Teste",
                    Email = "profissional@clinica.local",
                    SenhaHash = hash,
                    Papel = Papel.Profissional
                },
                new Usuario
                {
                    ClinicaId = clinica.Id,
                    Nome = "Recepção Teste",
                    Email = "recepcao@clinica.local",
                    SenhaHash = hash,
                    Papel = Papel.Recepcao
                });

            await db.SaveChangesAsync();
        }

        // Conta SuperAdmin (suporte/dono da plataforma) — independente do bloco acima, para não
        // exigir recriar o banco em clínicas já existentes. Só age se a senha estiver configurada
        // (sem default: não queremos um SuperAdmin com credencial previsível em produção).
        // Nunca deixa uma falha aqui derrubar a aplicação inteira (já aconteceu: e-mail
        // coincidindo com uma conta Admin existente estourava constraint única e crashava o app).
        try
        {
            var senhaSuperAdmin = config["Seed:SuperAdminSenha"];
            if (!string.IsNullOrWhiteSpace(senhaSuperAdmin))
            {
                var emailSuperAdmin = (config["Seed:SuperAdminEmail"] ?? "suporte@crm.local").ToLowerInvariant();
                var existente = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == emailSuperAdmin);

                if (existente is null)
                {
                    db.Usuarios.Add(new Usuario
                    {
                        ClinicaId = clinica.Id,
                        Nome = config["Seed:SuperAdminNome"] ?? "Suporte",
                        Email = emailSuperAdmin,
                        SenhaHash = hasher.Hash(senhaSuperAdmin),
                        Papel = Papel.SuperAdmin
                    });
                    await db.SaveChangesAsync();
                }
                else if (existente.Papel == Papel.Admin)
                {
                    // E-mail já é de uma conta Admin existente (ex.: o dono da plataforma se
                    // cadastrou como Admin da própria clínica antes) — promove em vez de duplicar.
                    existente.Papel = Papel.SuperAdmin;
                    existente.SenhaHash = hasher.Hash(senhaSuperAdmin);
                    existente.Ativo = true;
                    await db.SaveChangesAsync();
                }
                // Se o e-mail já pertence a Profissional/Recepção, não promove sozinho — coincidência
                // de e-mail não deve virar SuperAdmin sem confirmação manual.
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[DbSeeder] Falha ao semear/promover SuperAdmin (aplicação segue normalmente): {ex.Message}");
        }

        // Catálogo inicial da clínica (Seed:Procedimentos = true, padrão). Roda uma vez,
        // em banco sem procedimentos; a clínica adiciona/edita os demais pela tela de Catálogo.
        var seedProcedimentos = config.GetValue<bool?>("Seed:Procedimentos") ?? true;
        if (seedProcedimentos && !await db.Procedimentos.AnyAsync())
        {
            db.Procedimentos.AddRange(
                // Toxina botulínica
                new Procedimento { ClinicaId = clinica.Id, Nome = "Botox - terço superior", Categoria = "Toxina Botulínica", DuracaoMinutos = 30, ValorReferencia = 1200m, Ativo = true },
                new Procedimento { ClinicaId = clinica.Id, Nome = "Botox - Fullface", Categoria = "Toxina Botulínica", DuracaoMinutos = 45, ValorReferencia = 2500m, Ativo = true },
                // Preenchimento
                new Procedimento { ClinicaId = clinica.Id, Nome = "Preenchimento - Lábios", Categoria = "Preenchimento", DuracaoMinutos = 40, ValorReferencia = 1600m, Ativo = true },
                new Procedimento { ClinicaId = clinica.Id, Nome = "Preenchimento - Mento", Categoria = "Preenchimento", Descricao = "Valor a partir de.", DuracaoMinutos = 40, ValorReferencia = 1800m, Ativo = true },
                new Procedimento { ClinicaId = clinica.Id, Nome = "Preenchimento - Malar", Categoria = "Preenchimento", Descricao = "Valor a partir de.", DuracaoMinutos = 40, ValorReferencia = 1800m, Ativo = true },
                new Procedimento { ClinicaId = clinica.Id, Nome = "Preenchimento - Têmpora", Categoria = "Preenchimento", Descricao = "Valor a partir de.", DuracaoMinutos = 40, ValorReferencia = 1800m, Ativo = true },
                new Procedimento { ClinicaId = clinica.Id, Nome = "Preenchimento - Mandíbula", Categoria = "Preenchimento", Descricao = "Valor a partir de.", DuracaoMinutos = 40, ValorReferencia = 1800m, Ativo = true },
                new Procedimento { ClinicaId = clinica.Id, Nome = "Rinomodelação não cirúrgica", Categoria = "Preenchimento", DuracaoMinutos = 40, ValorReferencia = 2200m, Ativo = true },
                new Procedimento { ClinicaId = clinica.Id, Nome = "Bigode chinês", Categoria = "Preenchimento", DuracaoMinutos = 30, ValorReferencia = 1200m, Ativo = true },
                // Fios de sustentação
                new Procedimento { ClinicaId = clinica.Id, Nome = "Fios de sustentação", Categoria = "Fios de Sustentação", Descricao = "Valor a partir de.", DuracaoMinutos = 60, ValorReferencia = 2200m, Ativo = true },
                new Procedimento { ClinicaId = clinica.Id, Nome = "Fios lisos", Categoria = "Fios de Sustentação", Descricao = "Valor a partir de.", DuracaoMinutos = 60, ValorReferencia = 1200m, Ativo = true },
                // Bioestimulador
                new Procedimento { ClinicaId = clinica.Id, Nome = "Bioestimulador - rosto", Categoria = "Bioestimulador", DuracaoMinutos = 60, ValorReferencia = 2100m, Ativo = true },
                // Facial / outros
                new Procedimento { ClinicaId = clinica.Id, Nome = "Remoção de verrugas", Categoria = "Facial", Descricao = "Valor a partir de.", DuracaoMinutos = 30, ValorReferencia = 450m, Ativo = true },
                new Procedimento { ClinicaId = clinica.Id, Nome = "Resete Cell", Categoria = "Facial", Descricao = "Protocolo de 5 sessões.", DuracaoMinutos = 60, ValorReferencia = 2500m, Ativo = true },
                new Procedimento { ClinicaId = clinica.Id, Nome = "Limpeza de pele", Categoria = "Facial", DuracaoMinutos = 60, ValorReferencia = 180m, Ativo = true },
                new Procedimento { ClinicaId = clinica.Id, Nome = "Blefaroplastia sem corte", Categoria = "Facial", Descricao = "Protocolo de 3 sessões.", DuracaoMinutos = 45, ValorReferencia = 1000m, Ativo = true },
                new Procedimento { ClinicaId = clinica.Id, Nome = "Radiofrequência - rosto", Categoria = "Facial", Descricao = "1 sessão.", DuracaoMinutos = 30, ValorReferencia = 350m, Ativo = true });

            await db.SaveChangesAsync();
        }

        // Dados fictícios para apresentação ao vivo (Seed:Demo = true). Só no stack de DEMO —
        // nunca em produção. Só roda num banco sem pacientes.
        if (config.GetValue<bool?>("Seed:Demo") == true)
            await DemoSeeder.SeedAsync(db, clinica);
    }
}
