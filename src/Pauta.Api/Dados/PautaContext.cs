using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Pauta.Api.Modelos;

namespace Pauta.Api.Dados;

public abstract class PautaContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<Tarefa> Tarefas => Set<Tarefa>();
    public DbSet<Categoria> Categorias => Set<Categoria>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tarefa>(tarefa =>
        {
            tarefa.Property(t => t.Titulo).HasMaxLength(100).IsRequired();
            tarefa.Property(t => t.Descricao).HasMaxLength(1000);
            // Enums gravados como texto: o banco fica legível ("Pendente" em vez de 0).
            tarefa.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
            tarefa.Property(t => t.Prioridade).HasConversion<string>().HasMaxLength(10);
            tarefa.HasIndex(t => t.Data);
            tarefa.HasIndex(t => t.Status);
            tarefa.HasOne(t => t.Categoria)
                .WithMany(c => c.Tarefas)
                .HasForeignKey(t => t.CategoriaId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Categoria>(categoria =>
        {
            categoria.Property(c => c.Nome).HasMaxLength(30).IsRequired();
            categoria.Property(c => c.Cor).HasMaxLength(7).IsRequired();
            categoria.HasIndex(c => c.Nome).IsUnique();
            categoria.HasData(
                new Categoria { Id = 1, Nome = "Trabalho", Cor = "#6366f1" },
                new Categoria { Id = 2, Nome = "Estudos", Cor = "#0ea5e9" },
                new Categoria { Id = 3, Nome = "Pessoal", Cor = "#f59e0b" },
                new Categoria { Id = 4, Nome = "Saúde", Cor = "#10b981" });
        });
    }
}

// Um contexto por provedor, cada um com a sua pasta de migrations
// (Migrations/Sqlite e Migrations/SqlServer), já que o SQL gerado é diferente.

public sealed class PautaSqliteContext(DbContextOptions<PautaSqliteContext> options) : PautaContext(options);

public sealed class PautaSqlServerContext(DbContextOptions<PautaSqlServerContext> options) : PautaContext(options);

public sealed class FabricaSqliteDesign : IDesignTimeDbContextFactory<PautaSqliteContext>
{
    public PautaSqliteContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PautaSqliteContext>().UseSqlite("Data Source=design.db").Options);
}

public sealed class FabricaSqlServerDesign : IDesignTimeDbContextFactory<PautaSqlServerContext>
{
    public PautaSqlServerContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PautaSqlServerContext>().UseSqlServer("Server=localhost;Database=Pauta;Trusted_Connection=True;TrustServerCertificate=True").Options);
}
