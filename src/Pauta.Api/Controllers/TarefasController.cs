using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pauta.Api.Dados;
using Pauta.Api.Modelos;

namespace Pauta.Api.Controllers;

[ApiController]
[Route("api/tarefas")]
[Produces("application/json")]
public class TarefasController(PautaContext contexto, TimeProvider relogio) : ControllerBase
{
    private DateTime Agora => relogio.GetLocalNow().DateTime;

    /// <summary>Lista tarefas com filtros combináveis.</summary>
    /// <param name="busca">Trecho do título ou da descrição.</param>
    /// <param name="status">Pendente, EmAndamento ou Finalizado.</param>
    /// <param name="prioridade">Baixa, Media ou Alta.</param>
    /// <param name="categoriaId">Id da categoria.</param>
    /// <param name="de">Data inicial (inclusive), formato AAAA-MM-DD.</param>
    /// <param name="ate">Data final (inclusive), formato AAAA-MM-DD.</param>
    /// <param name="atrasadas">Somente tarefas não finalizadas com data já passada.</param>
    /// <param name="ordem">data (padrão), prioridade, titulo ou criacao.</param>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TarefaSaida>>> Listar(
        string? busca, StatusTarefa? status, Prioridade? prioridade, int? categoriaId,
        DateOnly? de, DateOnly? ate, bool atrasadas = false, string? ordem = "data")
    {
        var consulta = contexto.Tarefas.AsNoTracking().Include(t => t.Categoria).AsQueryable();

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var padrao = $"%{busca.Trim()}%";
            consulta = consulta.Where(t => EF.Functions.Like(t.Titulo, padrao) || EF.Functions.Like(t.Descricao!, padrao));
        }
        if (status is not null) consulta = consulta.Where(t => t.Status == status);
        if (prioridade is not null) consulta = consulta.Where(t => t.Prioridade == prioridade);
        if (categoriaId is not null) consulta = consulta.Where(t => t.CategoriaId == categoriaId);
        if (de is not null)
        {
            var inicio = de.Value.ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(t => t.Data >= inicio);
        }
        if (ate is not null)
        {
            var fim = ate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(t => t.Data < fim);
        }
        if (atrasadas)
        {
            var agora = Agora;
            consulta = consulta.Where(t => t.Status != StatusTarefa.Finalizado && t.Data < agora);
        }

        consulta = ordem?.ToLowerInvariant() switch
        {
            // Prioridade é gravada como texto; o CASE garante a ordem Alta → Média → Baixa.
            "prioridade" => consulta
                .OrderBy(t => t.Prioridade == Prioridade.Alta ? 0 : t.Prioridade == Prioridade.Media ? 1 : 2)
                .ThenBy(t => t.Data),
            "titulo" => consulta.OrderBy(t => t.Titulo),
            "criacao" => consulta.OrderByDescending(t => t.CriadaEm),
            _ => consulta.OrderBy(t => t.Data),
        };

        var agoraSaida = Agora;
        var tarefas = await consulta.ToListAsync();
        return Ok(tarefas.Select(t => Mapear(t, agoraSaida)));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TarefaSaida>> Obter(int id)
    {
        var tarefa = await contexto.Tarefas.AsNoTracking().Include(t => t.Categoria).FirstOrDefaultAsync(t => t.Id == id);
        return tarefa is null ? NotFound() : Ok(Mapear(tarefa, Agora));
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TarefaSaida>> Criar(TarefaEntrada entrada)
    {
        if (!await CategoriaValidaAsync(entrada.CategoriaId))
            return ValidationProblem(CategoriaInexistente());

        var tarefa = new Tarefa { CriadaEm = Agora };
        Aplicar(tarefa, entrada);
        contexto.Tarefas.Add(tarefa);
        await contexto.SaveChangesAsync();

        await contexto.Entry(tarefa).Reference(t => t.Categoria).LoadAsync();
        return CreatedAtAction(nameof(Obter), new { id = tarefa.Id }, Mapear(tarefa, Agora));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TarefaSaida>> Atualizar(int id, TarefaEntrada entrada)
    {
        var tarefa = await contexto.Tarefas.FindAsync(id);
        if (tarefa is null)
            return NotFound();
        if (!await CategoriaValidaAsync(entrada.CategoriaId))
            return ValidationProblem(CategoriaInexistente());

        Aplicar(tarefa, entrada);
        await contexto.SaveChangesAsync();

        await contexto.Entry(tarefa).Reference(t => t.Categoria).LoadAsync();
        return Ok(Mapear(tarefa, Agora));
    }

    /// <summary>Muda só o status (usado pelo quadro Kanban e pelo botão de concluir).</summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TarefaSaida>> AlterarStatus(int id, StatusEntrada entrada)
    {
        var tarefa = await contexto.Tarefas.Include(t => t.Categoria).FirstOrDefaultAsync(t => t.Id == id);
        if (tarefa is null)
            return NotFound();

        tarefa.AlterarStatus(entrada.Status!.Value, Agora);
        await contexto.SaveChangesAsync();
        return Ok(Mapear(tarefa, Agora));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Excluir(int id)
    {
        var removidas = await contexto.Tarefas.Where(t => t.Id == id).ExecuteDeleteAsync();
        return removidas == 0 ? NotFound() : NoContent();
    }

    private void Aplicar(Tarefa tarefa, TarefaEntrada entrada)
    {
        tarefa.Titulo = entrada.Titulo!.Trim();
        tarefa.Descricao = string.IsNullOrWhiteSpace(entrada.Descricao) ? null : entrada.Descricao.Trim();
        tarefa.Data = entrada.Data!.Value;
        tarefa.Prioridade = entrada.Prioridade;
        tarefa.CategoriaId = entrada.CategoriaId;
        tarefa.AlterarStatus(entrada.Status, Agora);
    }

    private async Task<bool> CategoriaValidaAsync(int? categoriaId) =>
        categoriaId is null || await contexto.Categorias.AnyAsync(c => c.Id == categoriaId);

    private ValidationProblemDetails CategoriaInexistente() =>
        new(new Dictionary<string, string[]> { ["CategoriaId"] = ["Categoria não encontrada."] });

    internal static TarefaSaida Mapear(Tarefa t, DateTime agora) => new(
        t.Id, t.Titulo, t.Descricao, t.Data, t.Status, t.Prioridade,
        t.Categoria is null ? null : new CategoriaResumo(t.Categoria.Id, t.Categoria.Nome, t.Categoria.Cor),
        t.CriadaEm, t.ConcluidaEm,
        Atrasada: t.Status != StatusTarefa.Finalizado && t.Data < agora);
}
