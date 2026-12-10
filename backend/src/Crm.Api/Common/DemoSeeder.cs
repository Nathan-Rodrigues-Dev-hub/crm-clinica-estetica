using Crm.Domain.Entities;
using Crm.Domain.Enums;
using Crm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crm.Api.Common;

/// <summary>
/// Popula um banco de DEMONSTRAÇÃO com dados 100% fictícios (pacientes, anamneses, fila de
/// triagem, agenda da semana), para apresentar o sistema ao vivo sem expor dado real.
///
/// Só roda com <c>Seed:Demo = true</c> e só num banco sem nenhum paciente — nunca mexe num
/// banco que já tem dados. As datas são relativas ao momento do seed: para a agenda ficar
/// "na semana certa", recrie o banco de demo pouco antes de apresentar (deploy/demo-reset.sh).
/// NUNCA ligue isto no stack de produção.
/// </summary>
public static class DemoSeeder
{
    private static readonly TimeZoneInfo FusoClinica = ObterFuso();

    private record PacienteDemo(string Nome, string Telefone, int AnoNasc, string Sexo, string? RedeSocial, string Motivo);

    // Nomes e contatos inventados. Telefones na faixa 0000-xxxx não existem.
    private static readonly PacienteDemo[] Pacientes =
    {
        new("Mariana Albuquerque Teles", "(21) 90000-1101", 1991, "F", "@mari.teles", "Quero suavizar as linhas de expressão da testa."),
        new("Beatriz Fontoura Lima", "(21) 90000-1102", 1987, "F", "@bia.fontoura", "Lábios mais definidos, sem exagero."),
        new("Camila Rezende Prado", "(21) 90000-1103", 1979, "F", null, "Flacidez no rosto, quero algo que estimule colágeno."),
        new("Daniela Castilho Moura", "(21) 90000-1104", 1995, "F", "@dani.castilho", "Pele oleosa e cravos, quero uma limpeza."),
        new("Fernanda Quintela Rocha", "(21) 90000-1105", 1983, "F", null, "Olheiras e pálpebra caída."),
        new("Gabriela Monteverde Sá", "(21) 90000-1106", 1990, "F", "@gabimonteverde", "Contorno da mandíbula mais marcado."),
        new("Helena Vasconcellos Dias", "(21) 90000-1107", 1975, "F", null, "Rugas ao redor dos olhos e na testa."),
        new("Isabela Navarro Pinheiro", "(21) 90000-1108", 1998, "F", "@isa.navarro", "Quero corrigir o dorso do nariz sem cirurgia."),
        new("Juliana Barreto Coelho", "(21) 90000-1109", 1985, "F", null, "Bigode chinês marcado."),
        new("Larissa Tavares Brandão", "(21) 90000-1110", 1993, "F", "@lari.tb", "Manchas e textura da pele."),
        new("Rafael Siqueira Antunes", "(21) 90000-1111", 1988, "M", null, "Linhas na testa e entre as sobrancelhas."),
        new("Patrícia Lacerda Mota", "(21) 90000-1112", 1981, "F", "@patilacerda", "Quero melhorar a sustentação do rosto."),
    };

    /// <summary>
    /// Apaga os dados de atendimento (pacientes, anamneses, triagem, agenda, mídia, links, auditoria)
    /// para a demo ser recriada. Clínica, usuários e catálogo ficam — assim o login de quem já
    /// estava com o app aberto continua valendo. Só para a demo.
    /// </summary>
    public static async Task ApagarTudoAsync(AppDbContext db)
    {
        var tipos = new[]
        {
            typeof(Paciente), typeof(Anamnese), typeof(SolicitacaoAtendimento), typeof(Agendamento),
            typeof(Midia), typeof(AnamneseLink), typeof(LogAuditoria)
        };
        var tabelas = tipos
            .Select(t => db.Model.FindEntityType(t)?.GetTableName())
            .Where(n => n is not null)
            .Select(n => $"\"{n}\"")
            .ToList();
#pragma warning disable EF1002 // nomes de tabela vêm do próprio modelo do EF, não de entrada externa
        await db.Database.ExecuteSqlRawAsync($"TRUNCATE {string.Join(", ", tabelas)} CASCADE");
#pragma warning restore EF1002
        Console.WriteLine("[DemoSeeder] Dados de atendimento da demo apagados para serem recriados.");
    }

    public const string CodigoPublicoDemo = "essenza";

    public static async Task SeedAsync(AppDbContext db, Clinica clinica)
    {
        // Link fixo da demo (/anamnese/c/essenza): é o que o QR code da apresentação abre.
        if (string.IsNullOrEmpty(clinica.CodigoPublico) || !clinica.LinkPublicoAtivo)
        {
            var codigoEmUso = await db.Clinicas.AnyAsync(c => c.CodigoPublico == CodigoPublicoDemo && c.Id != clinica.Id);
            clinica.CodigoPublico ??= codigoEmUso ? null : CodigoPublicoDemo;
            clinica.LinkPublicoAtivo = clinica.CodigoPublico is not null;
            await db.SaveChangesAsync();
        }

        if (await db.Pacientes.AnyAsync()) return;

        var procs = await db.Procedimentos.Where(p => p.ClinicaId == clinica.Id && p.Ativo).ToListAsync();
        var usuarios = await db.Usuarios.Where(u => u.ClinicaId == clinica.Id && u.Ativo).ToListAsync();
        var profissional = usuarios.FirstOrDefault(u => u.Papel == Papel.Profissional);
        var triador = usuarios.FirstOrDefault(u => u.Papel == Papel.Recepcao) ?? usuarios.FirstOrDefault();
        if (procs.Count == 0 || profissional is null || triador is null)
        {
            Console.Error.WriteLine("[DemoSeeder] Sem procedimentos/profissional no banco — demo não populada (ligue Seed:Procedimentos).");
            return;
        }

        // Nomes de apresentação no lugar de "Profissional Teste"/"Recepção Teste" do seed padrão.
        if (profissional.Nome == "Profissional Teste") profissional.Nome = "Dra. Ana Clara Menezes";
        if (triador.Papel == Papel.Recepcao && triador.Nome == "Recepção Teste") triador.Nome = "Júlia Nogueira";

        // Segunda profissional, para a agenda mostrar mais de uma coluna de atendimento.
        var profissional2 = usuarios.FirstOrDefault(u => u.Papel == Papel.Profissional && u.Id != profissional.Id);
        if (profissional2 is null && usuarios.Count(u => u.Papel == Papel.Profissional) < clinica.LimiteProfissionais)
        {
            profissional2 = new Usuario
            {
                ClinicaId = clinica.Id,
                Nome = "Dra. Renata Figueira",
                Email = "renata@clinica.local",
                SenhaHash = profissional.SenhaHash,
                Papel = Papel.Profissional
            };
            db.Usuarios.Add(profissional2);
        }
        var profissionais = profissional2 is null ? new[] { profissional } : new[] { profissional, profissional2 };

        Procedimento Proc(string trecho) =>
            procs.FirstOrDefault(p => p.Nome.Contains(trecho, StringComparison.OrdinalIgnoreCase)) ?? procs[0];

        var agoraUtc = DateTime.UtcNow;
        var hojeLocal = TimeZoneInfo.ConvertTimeFromUtc(agoraUtc, FusoClinica).Date;
        var rnd = new Random(42); // determinístico: toda demo nasce igual

        var pacientes = new List<Paciente>();
        var anamneses = new List<Anamnese>();
        for (var i = 0; i < Pacientes.Length; i++)
        {
            var d = Pacientes[i];
            var origemLink = i % 3 != 2;
            var paciente = new Paciente
            {
                ClinicaId = clinica.Id,
                Nome = d.Nome,
                Cpf = i == 7 ? null : GerarCpf(rnd), // uma paciente ainda sem CPF (mostra o "CPF pendente")
                CpfPendente = i == 7,
                Telefone = d.Telefone,
                DataNascimento = new DateOnly(d.AnoNasc, 1 + rnd.Next(12), 1 + rnd.Next(28)),
                Sexo = d.Sexo,
                Endereco = "Endereço fictício — Barra da Tijuca, Rio de Janeiro/RJ",
                RedeSocial = d.RedeSocial,
                Origem = origemLink ? OrigemPaciente.AutoCadastroLink : OrigemPaciente.Recepcao,
                CriadoEm = agoraUtc.AddDays(-(30 - i * 2))
            };
            pacientes.Add(paciente);

            var anamnese = new Anamnese
            {
                ClinicaId = clinica.Id,
                PacienteId = paciente.Id,
                DataPreenchimento = paciente.CriadoEm,
                CriadoEm = paciente.CriadoEm,
                Peso = 52 + rnd.Next(28),
                Altura = 1.55m + rnd.Next(25) / 100m,
                MotivoEstetico = d.Motivo,
                AceiteDeclaracao = true,
                DataHoraAceite = paciente.CriadoEm,
                Respostas = RespostasFicticias(i)
            };
            anamnese.RecalcularImc();
            anamneses.Add(anamnese);
        }
        db.Pacientes.AddRange(pacientes);
        db.Anamneses.AddRange(anamneses);

        // Procedimento de interesse de cada paciente (mesma ordem da lista acima).
        var interesse = new[]
        {
            Proc("terço superior"), Proc("Lábios"), Proc("Bioestimulador"), Proc("Limpeza"),
            Proc("Blefaroplastia"), Proc("Mandíbula"), Proc("Fullface"), Proc("Rinomodelação"),
            Proc("Bigode"), Proc("Resete"), Proc("terço superior"), Proc("Fios de sustentação"),
        };

        // ---- Agenda: passado recente (realizado/faltou) + semana atual + próximos dias ----
        // (pacienteIdx, diaRelativo, hora, minuto, profissionalIdx, status)
        var grade = new (int p, int dia, int h, int m, int prof, StatusAgendamento st)[]
        {
            (0, -6, 10, 0, 0, StatusAgendamento.Realizado),
            (2, -5, 14, 0, 0, StatusAgendamento.Realizado),
            (3, -4,  9, 0, 1, StatusAgendamento.Realizado),
            (6, -3, 16, 0, 0, StatusAgendamento.Faltou),
            (9, -2, 11, 0, 1, StatusAgendamento.Realizado),
            (1, -1, 15, 0, 0, StatusAgendamento.Cancelado),
            (1,  0,  9, 0, 0, StatusAgendamento.Agendado),
            (4,  0, 10, 30, 1, StatusAgendamento.Agendado),
            (5,  0, 14, 0, 0, StatusAgendamento.Agendado),
            (11, 0, 16, 0, 1, StatusAgendamento.Agendado),
            (7,  1, 10, 0, 0, StatusAgendamento.Agendado),
            (8,  1, 15, 0, 1, StatusAgendamento.Agendado),
            (10, 2,  9, 30, 0, StatusAgendamento.Agendado),
            (2,  3, 11, 0, 1, StatusAgendamento.Agendado),
            (0,  4, 14, 0, 0, StatusAgendamento.Agendado),
        };

        var agendamentos = new List<Agendamento>();
        foreach (var g in grade)
        {
            var proc = interesse[g.p];
            var inicio = LocalParaUtc(hojeLocal.AddDays(g.dia).AddHours(g.h).AddMinutes(g.m));
            agendamentos.Add(new Agendamento
            {
                ClinicaId = clinica.Id,
                PacienteId = pacientes[g.p].Id,
                UsuarioProfissionalId = profissionais[Math.Min(g.prof, profissionais.Length - 1)].Id,
                ProcedimentoId = proc.Id,
                Inicio = inicio,
                Fim = inicio.AddMinutes(proc.DuracaoMinutos),
                Status = g.st,
                ValorCobrado = g.st == StatusAgendamento.Realizado ? proc.ValorReferencia : null,
                Observacao = g.st == StatusAgendamento.Faltou ? "Não compareceu, sem aviso." : null,
                MotivoCancelamento = g.st == StatusAgendamento.Cancelado ? "Paciente pediu para remarcar." : null,
                CriadoEm = inicio.AddDays(-5) < agoraUtc ? inicio.AddDays(-5) : agoraUtc
            });
        }
        db.Agendamentos.AddRange(agendamentos);

        // ---- Triagem: uma solicitação por paciente, cada uma num estágio do fluxo ----
        for (var i = 0; i < pacientes.Count; i++)
        {
            var agendamento = agendamentos.FirstOrDefault(a => a.PacienteId == pacientes[i].Id);
            var s = new SolicitacaoAtendimento
            {
                ClinicaId = clinica.Id,
                PacienteId = pacientes[i].Id,
                AnamneseId = anamneses[i].Id,
                ProcedimentoInteresseId = interesse[i].Id,
                DataEnvio = anamneses[i].DataPreenchimento,
                CriadoEm = anamneses[i].DataPreenchimento
            };

            if (agendamento is not null)
            {
                s.Status = StatusSolicitacao.Agendada;
                s.AgendamentoId = agendamento.Id;
                agendamento.SolicitacaoAtendimentoId = s.Id;
                s.UsuarioTriagemId = triador.Id;
                s.DataDecisao = s.DataEnvio.AddHours(3);
            }
            db.Solicitacoes.Add(s);
        }

        // Solicitações novas na fila (o que a recepção vê ao abrir a Triagem) e uma recusada.
        var fila = new (string nome, string tel, int ano, string? proc, string? outro, string motivo, StatusSolicitacao st, int horasAtras)[]
        {
            ("Vitória Amaral Pacheco", "(21) 90000-1201", 1996, "Lábios", null, "Vi o resultado de uma amiga e quero algo natural.", StatusSolicitacao.Recebida, 2),
            ("Sofia Guimarães Leal", "(21) 90000-1202", 1989, "Fullface", null, "Primeira vez, quero entender o que é indicado pra mim.", StatusSolicitacao.Recebida, 5),
            ("Aline Moreira Campos", "(21) 90000-1203", 1984, null, "Harmonização de glúteo", "Gostaria de saber se a clínica faz.", StatusSolicitacao.Recebida, 20),
            ("Tatiana Ribeiro Falcão", "(21) 90000-1204", 1977, "Bioestimulador", null, "Flacidez no pescoço e no rosto.", StatusSolicitacao.EmTriagem, 26),
            ("Carolina Peixoto Ramos", "(21) 90000-1205", 1992, "Fios de sustentação", null, "Quero levantar a região das bochechas.", StatusSolicitacao.Recusada, 72),
        };
        foreach (var f in fila)
        {
            var criado = agoraUtc.AddHours(-f.horasAtras);
            var paciente = new Paciente
            {
                ClinicaId = clinica.Id,
                Nome = f.nome,
                Cpf = GerarCpf(rnd),
                CpfPendente = false,
                Telefone = f.tel,
                DataNascimento = new DateOnly(f.ano, 1 + rnd.Next(12), 1 + rnd.Next(28)),
                Sexo = "F",
                Origem = OrigemPaciente.AutoCadastroLink,
                CriadoEm = criado
            };
            var anamnese = new Anamnese
            {
                ClinicaId = clinica.Id,
                PacienteId = paciente.Id,
                DataPreenchimento = criado,
                CriadoEm = criado,
                Peso = 55 + rnd.Next(20),
                Altura = 1.58m + rnd.Next(18) / 100m,
                MotivoEstetico = f.motivo,
                AceiteDeclaracao = true,
                DataHoraAceite = criado,
                // A recusada é o caso "contraindicação": gestante.
                Respostas = f.st == StatusSolicitacao.Recusada
                    ? RespostasFicticias(0, gestante: true)
                    : RespostasFicticias(fila.Length + f.horasAtras)
            };
            // Casos para a demo dos alertas de contraindicação na triagem (#54).
            switch (f.nome)
            {
                case "Vitória Amaral Pacheco": // Impede: gestante pedindo preenchimento
                    anamnese.Respostas.Gestante = true;
                    anamnese.Respostas.SemanasGestacao = 14;
                    break;
                case "Tatiana Ribeiro Falcão": // Atenção: marcapasso + alergia
                    anamnese.Respostas.Marcapasso = true;
                    anamnese.Respostas.PossuiAlergia = true;
                    anamnese.Respostas.AlergiaDetalhe = "lidocaína";
                    break;
                case "Sofia Guimarães Leal": // Atenção: em tratamento médico
                    anamnese.Respostas.EmTratamentoMedico = true;
                    break;
            }
            anamnese.RecalcularImc();
            db.Pacientes.Add(paciente);
            db.Anamneses.Add(anamnese);
            db.Solicitacoes.Add(new SolicitacaoAtendimento
            {
                ClinicaId = clinica.Id,
                PacienteId = paciente.Id,
                AnamneseId = anamnese.Id,
                ProcedimentoInteresseId = f.proc is null ? null : Proc(f.proc).Id,
                ProcedimentoInteresseTexto = f.outro,
                DataEnvio = criado,
                CriadoEm = criado,
                Status = f.st,
                UsuarioTriagemId = f.st is StatusSolicitacao.Recebida ? null : triador.Id,
                DataDecisao = f.st == StatusSolicitacao.Recusada ? criado.AddHours(4) : null,
                MotivoRecusa = f.st == StatusSolicitacao.Recusada
                    ? "Gestante (24 semanas) — procedimento contraindicado. Retomar contato após o puerpério."
                    : null
            });
        }

        await db.SaveChangesAsync();
        Console.WriteLine("[DemoSeeder] Banco de demonstração populado com dados fictícios.");
    }

    private static RespostasAnamnese RespostasFicticias(int semente, bool gestante = false)
    {
        bool S(int k) => (semente + k) % 3 == 0;
        return new RespostasAnamnese
        {
            UsaLentesContato = S(1),
            EpilepsiaConvulsoes = false,
            FuncionamentoIntestinalRegular = !S(2),
            TratamentoFacialAnterior = S(0),
            IngereAgua = true,
            IngereBebidaAlcoolica = S(4),
            ExposicaoSol = S(5),
            ExposicaoSolFrequencia = S(5) ? "Fins de semana, praia" : null,
            UsaFiltroSolar = !S(6),
            PeriodoMenstrual = false,
            QualidadeSono = S(7) ? "Ruim" : "Boa",
            HorasSono = S(7) ? 5 : 7,
            ProteseCorporalFacial = false,
            Tabagismo = semente % 7 == 3,
            AlteracoesCardiacas = false,
            Marcapasso = false,
            Gestante = gestante,
            SemanasGestacao = gestante ? 24 : null,
            UsaCremesLocoes = S(8),
            CremesLocoesDetalhe = S(8) ? "Ácido hialurônico e vitamina C" : null,
            PraticaAtividadeFisica = !S(9),
            AtividadeFisicaDetalhe = !S(9) ? "Musculação 3x por semana" : null,
            UsaAnticoncepcional = S(10),
            AnticoncepcionalQual = S(10) ? "Oral" : null,
            PossuiAlergia = semente % 5 == 1,
            AlergiaDetalhe = semente % 5 == 1 ? "Dipirona" : null,
            BoaAlimentacao = !S(11),
            ProblemasDePele = S(12),
            EmTratamentoMedico = false,
            TumorLesaoPreCancerosa = false
        };
    }

    /// <summary>CPF fictício com dígitos verificadores válidos (passa na validação do sistema).</summary>
    private static string GerarCpf(Random rnd)
    {
        var d = new int[11];
        for (var i = 0; i < 9; i++) d[i] = rnd.Next(10);
        for (var pos = 9; pos <= 10; pos++)
        {
            var soma = 0;
            for (var i = 0; i < pos; i++) soma += d[i] * (pos + 1 - i);
            var resto = soma % 11;
            d[pos] = resto < 2 ? 0 : 11 - resto;
        }
        return string.Concat(d);
    }

    private static DateTime LocalParaUtc(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), FusoClinica);

    private static TimeZoneInfo ObterFuso()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); }
        catch { return TimeZoneInfo.CreateCustomTimeZone("BRT", TimeSpan.FromHours(-3), "BRT", "BRT"); }
    }
}
