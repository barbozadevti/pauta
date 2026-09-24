using System.Diagnostics;
using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.OpenApi.Models;
using Pauta.Api.Dados;

var builder = WebApplication.CreateBuilder(args);

var opcoesBanco = builder.Configuration.GetSection("Banco").Get<OpcoesBanco>() ?? new OpcoesBanco();
builder.Services.AdicionarBanco(opcoesBanco, Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Pauta API",
        Version = "v1",
        Description = "Gerenciador de tarefas: CRUD, filtros, quadro Kanban, calendário e painel de produtividade.",
    });
    o.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml"));
});

var app = builder.Build();

await app.Services.PrepararBancoAsync(opcoesBanco);

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI(o => o.DocumentTitle = "Pauta API");
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

// Usado pelo atalho da Área de Trabalho: abre o navegador quando o servidor fica pronto.
if (app.Configuration.GetValue<bool>("AbrirNavegador"))
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        var endereco = app.Urls.FirstOrDefault() ?? "http://localhost:5200";
        Process.Start(new ProcessStartInfo(endereco) { UseShellExecute = true });
    });
}

app.Run();

public partial class Program;
