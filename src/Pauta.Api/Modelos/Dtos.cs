using System.ComponentModel.DataAnnotations;

namespace Pauta.Api.Modelos;

public sealed class TarefaEntrada
{
    [Required(ErrorMessage = "Informe o título da tarefa.")]
    [StringLength(100, ErrorMessage = "O título pode ter no máximo 100 caracteres.")]
    public string? Titulo { get; set; }

    [StringLength(1000, ErrorMessage = "A descrição pode ter no máximo 1000 caracteres.")]
    public string? Descricao { get; set; }

    [Required(ErrorMessage = "Informe a data da tarefa.")]
    public DateTime? Data { get; set; }

    public StatusTarefa Status { get; set; } = StatusTarefa.Pendente;
    public Prioridade Prioridade { get; set; } = Prioridade.Media;
    public int? CategoriaId { get; set; }
}

public sealed class StatusEntrada
{
    [Required(ErrorMessage = "Informe o novo status.")]
    public StatusTarefa? Status { get; set; }
}

public sealed class CategoriaEntrada
{
    [Required(ErrorMessage = "Informe o nome da categoria.")]
    [StringLength(30, ErrorMessage = "O nome pode ter no máximo 30 caracteres.")]
    public string? Nome { get; set; }

    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "A cor deve estar no formato #RRGGBB.")]
    public string? Cor { get; set; }
}

public sealed record CategoriaResumo(int Id, string Nome, string Cor);

public sealed record TarefaSaida(
    int Id,
    string Titulo,
    string? Descricao,
    DateTime Data,
    StatusTarefa Status,
    Prioridade Prioridade,
    CategoriaResumo? Categoria,
    DateTime CriadaEm,
    DateTime? ConcluidaEm,
    bool Atrasada);

public sealed record CategoriaSaida(int Id, string Nome, string Cor, int Tarefas, int Pendentes);

public sealed record Painel(
    int Total,
    int Pendentes,
    int EmAndamento,
    int Finalizadas,
    int Atrasadas,
    int ParaHoje,
    int ProximosSeteDias,
    int ConcluidasNaSemana,
    double TaxaConclusao,
    IReadOnlyList<ContagemCategoria> PorCategoria,
    IReadOnlyList<ContagemPrioridade> PorPrioridade,
    IReadOnlyList<ContagemDia> ConclusoesUltimosDias);

public sealed record ContagemCategoria(string Categoria, string Cor, int Total, int Abertas);

public sealed record ContagemPrioridade(Prioridade Prioridade, int Abertas);

public sealed record ContagemDia(DateOnly Dia, int Concluidas);
