using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pauta.Api.Dados;
using Pauta.Api.Modelos;

namespace Pauta.Api.Controllers;

[ApiController]
[Route("api/painel")]
[Produces("application/json")]
public class PainelController(PautaContext contexto, TimeProvider relogio) : ControllerBase
{
    /// <summary>Resumo de produtividade: contagens, atrasos, categorias e conclusões dos últimos 7 dias.</summary>
    [HttpGet]
    public async Task<ActionResult<Painel>> Obter()
    {
        var agora = relogio.GetLocalNow().DateTime;
        var hoje = agora.Date;
        var amanha = hoje.AddDays(1);
        var daquiSeteDias = hoje.AddDays(8);
        var inicioSemana = hoje.AddDays(-6);

        var tarefas = contexto.Tarefas.AsNoTracking();
        var abertas = tarefas.Where(t => t.Status != StatusTarefa.Finalizado);

        var porStatus = await tarefas
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Quantidade = g.Count() })
            .ToDictionaryAsync(g => g.Status, g => g.Quantidade);
        int Contar(StatusTarefa s) => porStatus.GetValueOrDefault(s);

        var total = porStatus.Values.Sum();
        var atrasadas = await abertas.CountAsync(t => t.Data < agora);
        var paraHoje = await abertas.CountAsync(t => t.Data >= hoje && t.Data < amanha);
        var proximos = await abertas.CountAsync(t => t.Data >= amanha && t.Data < daquiSeteDias);

        // Filtra e ordena antes de projetar no record: o EF não traduz Where/OrderBy sobre a projeção.
        var porCategoria = await contexto.Categorias.AsNoTracking()
            .Where(c => c.Tarefas.Any())
            .OrderByDescending(c => c.Tarefas.Count(t => t.Status != StatusTarefa.Finalizado))
            .ThenBy(c => c.Nome)
            .Select(c => new ContagemCategoria(
                c.Nome, c.Cor, c.Tarefas.Count, c.Tarefas.Count(t => t.Status != StatusTarefa.Finalizado)))
            .ToListAsync();

        var porPrioridade = await abertas
            .GroupBy(t => t.Prioridade)
            .Select(g => new ContagemPrioridade(g.Key, g.Count()))
            .ToListAsync();

        var conclusoes = await tarefas
            .Where(t => t.ConcluidaEm >= inicioSemana)
            .Select(t => t.ConcluidaEm!.Value)
            .ToListAsync();
        var ultimosDias = Enumerable.Range(0, 7)
            .Select(i => DateOnly.FromDateTime(inicioSemana.AddDays(i)))
            .Select(dia => new ContagemDia(dia, conclusoes.Count(c => DateOnly.FromDateTime(c) == dia)))
            .ToList();

        return Ok(new Painel(
            total, Contar(StatusTarefa.Pendente), Contar(StatusTarefa.EmAndamento), Contar(StatusTarefa.Finalizado),
            atrasadas, paraHoje, proximos,
            ConcluidasNaSemana: conclusoes.Count,
            TaxaConclusao: total == 0 ? 0 : Math.Round(Contar(StatusTarefa.Finalizado) * 100.0 / total, 1),
            porCategoria,
            [.. new[] { Prioridade.Alta, Prioridade.Media, Prioridade.Baixa }
                .Select(p => new ContagemPrioridade(p, porPrioridade.FirstOrDefault(x => x.Prioridade == p)?.Abertas ?? 0))],
            ultimosDias));
    }
}
