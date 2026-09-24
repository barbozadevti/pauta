using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Pauta.Tests;

/// <summary>Relógio parado em 24/09/2026 12:00, para "hoje" e "atrasada" serem previsíveis.</summary>
public sealed class RelogioFixo : TimeProvider
{
    public static readonly DateTime Agora = new(2026, 9, 24, 12, 0, 0);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => new(Agora, TimeSpan.Zero);
}

/// <summary>
/// API com banco novo e as tarefas de exemplo: SQLite num arquivo temporário ou, se a variável
/// PAUTA_SQLSERVER tiver uma connection string (sem Database), um banco SQL Server criado
/// pelas migrations e apagado no fim.
/// </summary>
public sealed class PautaFactory : WebApplicationFactory<Program>
{
    private static readonly string? Servidor = Environment.GetEnvironmentVariable("PAUTA_SQLSERVER");
    private readonly string _nome = $"pauta_teste_{Guid.NewGuid():N}";

    private string ArquivoSqlite => Path.Combine(Path.GetTempPath(), $"{_nome}.db");

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        if (string.IsNullOrWhiteSpace(Servidor))
        {
            builder.UseSetting("Banco:Provedor", "Sqlite");
            builder.UseSetting("Banco:ConnectionString", $"Data Source={ArquivoSqlite}");
        }
        else
        {
            builder.UseSetting("Banco:Provedor", "SqlServer");
            builder.UseSetting("Banco:ConnectionString", new SqlConnectionStringBuilder(Servidor) { InitialCatalog = _nome }.ToString());
        }

        builder.ConfigureServices(s =>
        {
            s.RemoveAll<TimeProvider>();
            s.AddSingleton<TimeProvider>(new RelogioFixo());
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (string.IsNullOrWhiteSpace(Servidor))
        {
            SqliteConnection.ClearAllPools();
            File.Delete(ArquivoSqlite);
            return;
        }

        // O descarte pode ser chamado mais de uma vez (Dispose e DisposeAsync).
        SqlConnection.ClearAllPools();
        using var conexao = new SqlConnection(Servidor);
        conexao.Open();
        using var comando = new SqlCommand(
            $"IF DB_ID(N'{_nome}') IS NOT NULL BEGIN ALTER DATABASE [{_nome}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_nome}]; END",
            conexao);
        comando.ExecuteNonQuery();
    }
}

internal static class Json
{
    public static async Task<JsonElement> LerAsync(this HttpResponseMessage resposta) =>
        await resposta.Content.ReadFromJsonAsync<JsonElement>();

    public static string[] Titulos(this JsonElement[] tarefas) =>
        tarefas.Select(t => t.GetProperty("titulo").GetString()!).ToArray();
}

/// <summary>Consultas sobre os dados de exemplo (nenhum teste aqui altera o banco).</summary>
public sealed class ConsultaTests(PautaFactory factory) : IClassFixture<PautaFactory>
{
    private readonly HttpClient _cliente = factory.CreateClient();

    private Task<JsonElement[]?> Listar(string filtros = "") =>
        _cliente.GetFromJsonAsync<JsonElement[]>($"/api/tarefas{filtros}");

    [Fact]
    public async Task PrimeiraExecucao_CriaExemplosECategorias()
    {
        Assert.Equal(14, (await Listar())!.Length);
        var categorias = await _cliente.GetFromJsonAsync<JsonElement[]>("/api/categorias");
        Assert.Equal(["Estudos", "Pessoal", "Saúde", "Trabalho"], categorias!.Select(c => c.GetProperty("nome").GetString()));
    }

    [Fact]
    public async Task Atrasadas_SaoAsAbertasComDataPassada()
    {
        var atrasadas = await Listar("?atrasadas=true");
        Assert.Equal(["Revisar relatório de indicadores", "Pagar conta de internet", "Reunião de planejamento da sprint"], atrasadas!.Titulos());
        Assert.All(atrasadas!, t => Assert.True(t.GetProperty("atrasada").GetBoolean()));
    }

    [Fact]
    public async Task Filtros_SaoCombinaveis()
    {
        Assert.Equal(3, (await Listar("?de=2026-09-24&ate=2026-09-24"))!.Length);
        Assert.Equal(["Estudar Entity Framework: migrations"], (await Listar("?busca=entity"))!.Titulos());
        Assert.Equal(4, (await Listar("?status=Finalizado"))!.Length);
        var altasDeTrabalho = await Listar("?prioridade=Alta&categoriaId=1&status=Pendente");
        Assert.Equal(["Revisar relatório de indicadores", "Enviar proposta ao cliente"], altasDeTrabalho!.Titulos());
    }

    [Fact]
    public async Task OrdemPorPrioridade_ComecaPelasAltas()
    {
        var prioridades = (await Listar("?ordem=prioridade"))!.Select(t => t.GetProperty("prioridade").GetString()).ToList();
        var esperado = prioridades.OrderBy(p => p switch { "Alta" => 0, "Media" => 1, _ => 2 }).ToList();
        Assert.Equal(esperado, prioridades);
    }

    [Fact]
    public async Task Painel_ResumeOsExemplos()
    {
        var painel = await _cliente.GetFromJsonAsync<JsonElement>("/api/painel");
        Assert.Equal(14, painel.GetProperty("total").GetInt32());
        Assert.Equal(4, painel.GetProperty("finalizadas").GetInt32());
        Assert.Equal(1, painel.GetProperty("emAndamento").GetInt32());
        Assert.Equal(3, painel.GetProperty("atrasadas").GetInt32());
        Assert.Equal(2, painel.GetProperty("paraHoje").GetInt32());
        Assert.Equal(4, painel.GetProperty("concluidasNaSemana").GetInt32());
        Assert.Equal(28.6, painel.GetProperty("taxaConclusao").GetDouble());
        Assert.Equal(7, painel.GetProperty("conclusoesUltimosDias").GetArrayLength());
    }

    [Fact]
    public async Task FiltroInvalido_Retorna400()
    {
        var resposta = await _cliente.GetAsync("/api/tarefas?status=Qualquer");
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}

/// <summary>Cadastro, edição, mudança de status e exclusão.</summary>
public sealed class CadastroTests(PautaFactory factory) : IClassFixture<PautaFactory>
{
    private readonly HttpClient _cliente = factory.CreateClient();

    [Fact]
    public async Task CicloDeVida_DaTarefa()
    {
        var criada = await _cliente.PostAsJsonAsync("/api/tarefas", new
        {
            titulo = "  Preparar apresentação  ", descricao = "Slides do projeto", data = "2026-09-30T15:00:00",
            prioridade = "Alta", categoriaId = 1,
        });
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var tarefa = await criada.LerAsync();
        var id = tarefa.GetProperty("id").GetInt32();
        Assert.Equal("Preparar apresentação", tarefa.GetProperty("titulo").GetString());
        Assert.Equal("Pendente", tarefa.GetProperty("status").GetString());
        Assert.Equal("Trabalho", tarefa.GetProperty("categoria").GetProperty("nome").GetString());
        Assert.Equal($"/api/tarefas/{id}", criada.Headers.Location!.AbsolutePath);

        var concluida = await (await _cliente.PatchAsJsonAsync($"/api/tarefas/{id}/status", new { status = "Finalizado" })).LerAsync();
        Assert.Equal("2026-09-24T12:00:00", concluida.GetProperty("concluidaEm").GetString());

        var reaberta = await (await _cliente.PatchAsJsonAsync($"/api/tarefas/{id}/status", new { status = "EmAndamento" })).LerAsync();
        Assert.Equal(JsonValueKind.Null, reaberta.GetProperty("concluidaEm").ValueKind);

        var editada = await (await _cliente.PutAsJsonAsync($"/api/tarefas/{id}", new
        {
            titulo = "Preparar apresentação final", data = "2026-10-01T10:00:00", status = "EmAndamento", prioridade = "Media",
        })).LerAsync();
        Assert.Equal("Media", editada.GetProperty("prioridade").GetString());
        Assert.Equal(JsonValueKind.Null, editada.GetProperty("categoria").ValueKind);

        Assert.Equal(HttpStatusCode.NoContent, (await _cliente.DeleteAsync($"/api/tarefas/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync($"/api/tarefas/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.DeleteAsync($"/api/tarefas/{id}")).StatusCode);
    }

    [Fact]
    public async Task Validacao_ExplicaCadaCampo()
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/tarefas", new { titulo = "", descricao = new string('x', 1001) });
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erros = (await resposta.LerAsync()).GetProperty("errors");
        Assert.True(erros.TryGetProperty("Titulo", out _));
        Assert.True(erros.TryGetProperty("Data", out _));
        Assert.True(erros.TryGetProperty("Descricao", out _));

        var semCategoria = await _cliente.PostAsJsonAsync("/api/tarefas", new { titulo = "X", data = "2026-10-01T10:00:00", categoriaId = 999 });
        Assert.Equal(HttpStatusCode.BadRequest, semCategoria.StatusCode);
        Assert.True((await semCategoria.LerAsync()).GetProperty("errors").TryGetProperty("CategoriaId", out _));
    }

    [Fact]
    public async Task Categorias_NomeUnicoEExclusaoPreservaTarefas()
    {
        Assert.Equal(HttpStatusCode.Conflict, (await _cliente.PostAsJsonAsync("/api/categorias", new { nome = "trabalho" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _cliente.PostAsJsonAsync("/api/categorias", new { nome = "Casa", cor = "vermelho" })).StatusCode);

        var casa = await (await _cliente.PostAsJsonAsync("/api/categorias", new { nome = "Casa", cor = "#ef4444" })).LerAsync();
        var idCasa = casa.GetProperty("id").GetInt32();
        var tarefa = await (await _cliente.PostAsJsonAsync("/api/tarefas", new { titulo = "Lavar o carro", data = "2026-09-27T09:00:00", categoriaId = idCasa })).LerAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await _cliente.DeleteAsync($"/api/categorias/{idCasa}")).StatusCode);
        var semCategoria = await _cliente.GetFromJsonAsync<JsonElement>($"/api/tarefas/{tarefa.GetProperty("id").GetInt32()}");
        Assert.Equal(JsonValueKind.Null, semCategoria.GetProperty("categoria").ValueKind);
    }
}
