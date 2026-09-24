namespace Pauta.Api.Modelos;

public enum StatusTarefa { Pendente, EmAndamento, Finalizado }

public enum Prioridade { Baixa, Media, Alta }

public class Tarefa
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string? Descricao { get; set; }

    /// <summary>Data e hora previstas para a tarefa.</summary>
    public DateTime Data { get; set; }

    public StatusTarefa Status { get; set; } = StatusTarefa.Pendente;
    public Prioridade Prioridade { get; set; } = Prioridade.Media;

    public int? CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    public DateTime CriadaEm { get; set; }

    /// <summary>Preenchida quando a tarefa passa para Finalizado; limpa se ela for reaberta.</summary>
    public DateTime? ConcluidaEm { get; set; }

    public void AlterarStatus(StatusTarefa novo, DateTime agora)
    {
        if (novo == Status)
            return;
        Status = novo;
        ConcluidaEm = novo == StatusTarefa.Finalizado ? agora : null;
    }
}

public class Categoria
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";

    /// <summary>Cor no formato #RRGGBB, usada nas etiquetas do front-end.</summary>
    public string Cor { get; set; } = "#6366f1";

    public List<Tarefa> Tarefas { get; set; } = [];
}
