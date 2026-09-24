using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pauta.Api.Dados;
using Pauta.Api.Modelos;

namespace Pauta.Api.Controllers;

[ApiController]
[Route("api/categorias")]
[Produces("application/json")]
public class CategoriasController(PautaContext contexto) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoriaSaida>>> Listar() =>
        Ok(await contexto.Categorias
            .OrderBy(c => c.Nome)
            .Select(c => new CategoriaSaida(
                c.Id, c.Nome, c.Cor,
                c.Tarefas.Count,
                c.Tarefas.Count(t => t.Status != StatusTarefa.Finalizado)))
            .ToListAsync());

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CategoriaSaida>> Criar(CategoriaEntrada entrada)
    {
        var nome = entrada.Nome!.Trim();
        if (await NomeEmUsoAsync(nome, null))
            return Conflict(new ProblemDetails { Title = $"Já existe a categoria \"{nome}\"." });

        var categoria = new Categoria { Nome = nome, Cor = entrada.Cor ?? "#6366f1" };
        contexto.Categorias.Add(categoria);
        await contexto.SaveChangesAsync();
        return CreatedAtAction(nameof(Listar), null, new CategoriaSaida(categoria.Id, categoria.Nome, categoria.Cor, 0, 0));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Atualizar(int id, CategoriaEntrada entrada)
    {
        var categoria = await contexto.Categorias.FindAsync(id);
        if (categoria is null)
            return NotFound();

        var nome = entrada.Nome!.Trim();
        if (await NomeEmUsoAsync(nome, id))
            return Conflict(new ProblemDetails { Title = $"Já existe a categoria \"{nome}\"." });

        categoria.Nome = nome;
        categoria.Cor = entrada.Cor ?? categoria.Cor;
        await contexto.SaveChangesAsync();
        return Ok(new CategoriaResumo(categoria.Id, categoria.Nome, categoria.Cor));
    }

    /// <summary>Exclui a categoria; as tarefas dela ficam sem categoria (não são apagadas).</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Excluir(int id)
    {
        var categoria = await contexto.Categorias.Include(c => c.Tarefas).FirstOrDefaultAsync(c => c.Id == id);
        if (categoria is null)
            return NotFound();

        contexto.Categorias.Remove(categoria);
        await contexto.SaveChangesAsync();
        return NoContent();
    }

    private Task<bool> NomeEmUsoAsync(string nome, int? ignorarId) =>
        contexto.Categorias.AnyAsync(c => c.Nome.ToLower() == nome.ToLower() && c.Id != ignorarId);
}
