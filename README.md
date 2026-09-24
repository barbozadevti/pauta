<p align="center">
  <img src="assets/pauta.png" width="88" alt="Pauta">
</p>

<h1 align="center">Pauta</h1>

<p align="center">
  Gerenciador de tarefas com visão do dia, quadro Kanban, calendário e painel de produtividade.<br>
  <b>.NET 9 · ASP.NET Core Web API · Entity Framework Core · SQLite / SQL Server · Swagger · HTML + CSS + JavaScript</b>
</p>

<p align="center">
  <a href="https://github.com/barbozadevti/pauta/actions/workflows/ci.yml"><img src="https://github.com/barbozadevti/pauta/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
</p>

<p align="center">
  <img src="docs/telas/hoje.png" alt="Tela Hoje do Pauta" width="860">
</p>

---

## Sobre

O Pauta começou como uma API de tarefas com Entity Framework e virou um sistema completo para organizar a rotina:

- **Hoje**: saudação do dia, tarefas **atrasadas** em destaque, o que vence hoje e os próximos 7 dias. Conclua com um clique.
- **Tarefas**: busca por título ou descrição, filtros combináveis (status, prioridade, categoria, período), ordenação e gestão de **categorias coloridas**.
- **Quadro**: Kanban com **arrastar e soltar** entre *Pendente*, *Em andamento* e *Finalizado*.
- **Calendário**: visão do mês. Clique num dia para criar uma tarefa já com a data.
- **Painel**: concluídas nos últimos 7 dias, taxa de conclusão, abertas por categoria e por prioridade.
- **API documentada** no Swagger, em `/swagger`.

A data de conclusão é registrada automaticamente quando a tarefa é finalizada, e limpa se ela for reaberta.

O escopo foi definido com **Lean Inception** (visão, personas, jornadas, sequenciador e MVP): veja [docs/lean-inception.md](docs/lean-inception.md).

## Telas

| Quadro Kanban | Calendário |
|---|---|
| ![Quadro](docs/telas/quadro.png) | ![Calendário](docs/telas/calendario.png) |

| Painel | API (Swagger) |
|---|---|
| ![Painel](docs/telas/painel.png) | ![Swagger](docs/telas/swagger.png) |

## Como executar

### Com um clique (Windows)
Dê dois cliques em **`Abrir Pauta.cmd`** (ou no atalho *Pauta* da Área de Trabalho). O navegador abre em `http://localhost:5200`.

### Pelo terminal
Pré-requisito: [.NET 9 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/Pauta.Api
```

Na primeira execução, as **migrations** são aplicadas automaticamente e o banco SQLite é criado em `src/Pauta.Api/App_Data/pauta.db`, já com categorias e tarefas de exemplo. Para desligar os exemplos, use `"CriarExemplos": false` em `appsettings.json`.

### Testes

```bash
dotnet test
```

Testes de integração com `WebApplicationFactory`, cobrindo filtros, ordenação por prioridade, tarefas atrasadas, ciclo de vida do status, validações, categorias e painel. O relógio é injetado (`TimeProvider`), então "hoje" e "atrasada" são sempre previsíveis. Rodam no GitHub Actions a cada push.

Para rodar os mesmos testes contra o **SQL Server**, informe o servidor (sem `Database`); cada classe de teste cria um banco temporário e o apaga no fim:

```powershell
$env:PAUTA_SQLSERVER = "Server=localhost\sqlexpress;Trusted_Connection=True;TrustServerCertificate=True"
dotnet test
```

## Usando o SQL Server

Em `src/Pauta.Api/appsettings.json`:

```json
"Banco": {
  "Provedor": "SqlServer",
  "ConnectionString": "Server=localhost\\sqlexpress;Database=Pauta;Trusted_Connection=True;TrustServerCertificate=True"
}
```

Cada provedor tem o seu `DbContext` e as suas migrations (`Migrations/Sqlite` e `Migrations/SqlServer`), porque o SQL gerado é diferente. Para criar uma migration nova:

```bash
cd src/Pauta.Api
dotnet ef migrations add NomeDaMudanca --context PautaSqliteContext --output-dir Migrations/Sqlite
dotnet ef migrations add NomeDaMudanca --context PautaSqlServerContext --output-dir Migrations/SqlServer
```

## API

| Verbo | Rota | Descrição |
|---|---|---|
| GET | `/api/tarefas?busca=&status=&prioridade=&categoriaId=&de=&ate=&atrasadas=&ordem=` | Lista com filtros combináveis |
| GET | `/api/tarefas/{id}` | Detalhe |
| POST | `/api/tarefas` | Cria (`201` + `Location`) |
| PUT | `/api/tarefas/{id}` | Atualiza |
| PATCH | `/api/tarefas/{id}/status` | Muda só o status (Kanban e botão de concluir) |
| DELETE | `/api/tarefas/{id}` | Exclui |
| GET / POST / PUT / DELETE | `/api/categorias`, `/api/categorias/{id}` | Categorias (nome único, cor `#RRGGBB`) |
| GET | `/api/painel` | Indicadores de produtividade |

Exemplo de tarefa:

```json
{
  "titulo": "Enviar proposta ao cliente",
  "descricao": "Versão final com o orçamento",
  "data": "2026-09-25T14:00:00",
  "status": "Pendente",
  "prioridade": "Alta",
  "categoriaId": 1
}
```

Erros de validação voltam no padrão *ProblemDetails* (`400` com a mensagem de cada campo), nome de categoria repetido retorna `409`, e registro inexistente retorna `404`.

## Estrutura

```
├── .github/workflows/ci.yml       # build e testes a cada push
├── Abrir Pauta.cmd                # inicia o sistema com um clique
├── docs/
│   ├── lean-inception.md
│   └── telas/                     # capturas de tela
├── src/Pauta.Api/
│   ├── Controllers/               # Tarefas, Categorias e Painel
│   ├── Dados/                     # DbContext, provedores e dados de exemplo
│   ├── Migrations/                # Sqlite/ e SqlServer/
│   ├── Modelos/                   # entidades, DTOs e validações
│   └── wwwroot/                   # frontend (HTML, CSS, JS)
└── tests/Pauta.Tests/             # testes de integração
```

## Modelo de dados

- **Tarefa**: Id, Titulo, Descricao, Data, Status (*Pendente*, *EmAndamento*, *Finalizado*), Prioridade (*Baixa*, *Media*, *Alta*), CategoriaId, CriadaEm, ConcluidaEm
- **Categoria**: Id, Nome (único), Cor. Ao excluir, as tarefas ficam sem categoria (`ON DELETE SET NULL`).

Status e prioridade são gravados como texto, para o banco ficar legível.
