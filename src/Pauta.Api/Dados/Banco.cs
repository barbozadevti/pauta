using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pauta.Api.Modelos;

namespace Pauta.Api.Dados;

public enum Provedor { Sqlite, SqlServer }

public sealed class OpcoesBanco
{
    public Provedor Provedor { get; set; } = Provedor.Sqlite;
    public string ConnectionString { get; set; } = "Data Source=pauta.db";

    /// <summary>Cria tarefas de exemplo na primeira execução, para o sistema não abrir vazio.</summary>
    public bool CriarExemplos { get; set; } = true;
}

public static class ConfiguracaoBanco
{
    public static IServiceCollection AdicionarBanco(this IServiceCollection services, OpcoesBanco opcoes, string pastaDados)
    {
        if (opcoes.Provedor == Provedor.SqlServer)
        {
            services.AddDbContext<PautaSqlServerContext>(o => o.UseSqlServer(opcoes.ConnectionString));
            services.AddScoped<PautaContext>(sp => sp.GetRequiredService<PautaSqlServerContext>());
        }
        else
        {
            var connectionString = CaminhoSqlite(opcoes.ConnectionString, pastaDados);
            services.AddDbContext<PautaSqliteContext>(o => o.UseSqlite(connectionString));
            services.AddScoped<PautaContext>(sp => sp.GetRequiredService<PautaSqliteContext>());
        }
        return services;
    }

    /// <summary>Aplica as migrations pendentes e, se o banco estiver vazio, cria as tarefas de exemplo.</summary>
    public static async Task PrepararBancoAsync(this IServiceProvider services, OpcoesBanco opcoes)
    {
        await using var escopo = services.CreateAsyncScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<PautaContext>();
        await contexto.Database.MigrateAsync();

        if (opcoes.CriarExemplos && !await contexto.Tarefas.AnyAsync())
        {
            var agora = escopo.ServiceProvider.GetRequiredService<TimeProvider>().GetLocalNow().DateTime;
            contexto.Tarefas.AddRange(Exemplos.Gerar(agora));
            await contexto.SaveChangesAsync();
        }
    }

    private static string CaminhoSqlite(string connectionString, string pastaDados)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);
        if (builder.DataSource != ":memory:" && !Path.IsPathRooted(builder.DataSource))
        {
            Directory.CreateDirectory(pastaDados);
            builder.DataSource = Path.Combine(pastaDados, builder.DataSource);
        }
        return builder.ToString();
    }
}

/// <summary>Tarefas de exemplo com datas relativas a hoje, para as telas mostrarem algo real.</summary>
public static class Exemplos
{
    public static IEnumerable<Tarefa> Gerar(DateTime agora)
    {
        var hoje = agora.Date;
        Tarefa Nova(string titulo, int dias, int hora, Prioridade prioridade, int categoria,
            StatusTarefa status = StatusTarefa.Pendente, string? descricao = null)
        {
            var tarefa = new Tarefa
            {
                Titulo = titulo,
                Descricao = descricao,
                Data = hoje.AddDays(dias).AddHours(hora),
                Prioridade = prioridade,
                CategoriaId = categoria,
                CriadaEm = agora.AddDays(-7),
            };
            tarefa.AlterarStatus(status, status == StatusTarefa.Finalizado ? hoje.AddDays(Math.Min(dias, 0)).AddHours(hora + 1) : agora);
            return tarefa;
        }

        return
        [
            Nova("Revisar relatório de indicadores", -2, 10, Prioridade.Alta, 1, descricao: "Conferir os números do trimestre antes da reunião."),
            Nova("Pagar conta de internet", -1, 9, Prioridade.Media, 3),
            Nova("Reunião de planejamento da sprint", 0, 9, Prioridade.Alta, 1, StatusTarefa.EmAndamento),
            Nova("Estudar Entity Framework: migrations", 0, 19, Prioridade.Media, 2, descricao: "Criar uma migration nova e aplicar com dotnet ef database update."),
            Nova("Academia", 0, 7, Prioridade.Baixa, 4, StatusTarefa.Finalizado),
            Nova("Enviar proposta ao cliente", 1, 14, Prioridade.Alta, 1),
            Nova("Consulta médica de rotina", 2, 8, Prioridade.Media, 4),
            Nova("Assistir aula de LINQ", 3, 20, Prioridade.Baixa, 2),
            Nova("Comprar presente de aniversário", 5, 18, Prioridade.Media, 3),
            Nova("Publicar projeto no GitHub", 6, 21, Prioridade.Alta, 2, descricao: "README com prints, testes e CI."),
            Nova("Organizar arquivos do computador", 10, 15, Prioridade.Baixa, 3),
            Nova("Configurar ambiente .NET 9", -3, 20, Prioridade.Media, 2, StatusTarefa.Finalizado),
            Nova("Entregar documentação do projeto", -1, 17, Prioridade.Alta, 1, StatusTarefa.Finalizado),
            Nova("Caminhada no parque", -4, 7, Prioridade.Baixa, 4, StatusTarefa.Finalizado),
        ];
    }
}
