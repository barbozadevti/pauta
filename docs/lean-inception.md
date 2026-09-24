# Lean Inception — Pauta

> Decisões de produto do Pauta no formato Lean Inception (Paulo Caroli):
> visão → escopo → personas → jornadas → funcionalidades → sequenciamento → MVP.

---

## 1. Visão do produto

**Para** profissionais e estudantes que equilibram trabalho, estudos e vida pessoal
**cujo** problema é perder prazos e não enxergar o que é prioridade no dia,
**o Pauta** é um gerenciador de tarefas na web
**que** mostra o que fazer hoje, o que está atrasado e como anda a produtividade da semana.
**Diferente de** listas soltas em papel, bloco de notas ou planilhas,
**o nosso produto** reúne lista, quadro Kanban, calendário e painel sobre os mesmos dados, e abre com um clique.

## 2. O produto É / NÃO É / FAZ / NÃO FAZ

| É | NÃO É |
|---|---|
| Um organizador pessoal de tarefas | Uma ferramenta de gestão de equipes (Jira, Trello corporativo) |
| Uma API REST documentada (Swagger) com interface web | Um aplicativo mobile nativo |
| Um sistema que roda local, sem instalar banco | Um serviço na nuvem com contas de usuário (nesta versão) |

| FAZ | NÃO FAZ |
|---|---|
| Cadastra, edita, conclui e exclui tarefas | Envia lembretes por e-mail ou push |
| Organiza por status, prioridade e categoria colorida | Compartilha tarefas com outras pessoas |
| Destaca atrasadas e o que vence hoje | Controla horas trabalhadas (timesheet) |
| Move tarefas no quadro Kanban arrastando | Sincroniza com Google Agenda/Outlook (ainda) |
| Mostra o mês no calendário e a produtividade no painel | Cria tarefas recorrentes (ainda) |

## 3. Objetivos do produto

1. **Nunca perder um prazo**: atrasadas e tarefas do dia sempre visíveis ao abrir.
2. **Priorizar com clareza**: separar o urgente do que pode esperar (prioridade + categoria).
3. **Enxergar o fluxo**: ver o que está pendente, em andamento e finalizado de relance.
4. **Medir a evolução**: saber quantas tarefas foram concluídas na semana.

## 4. Personas

### Camila, analista em home office (29 anos)
- **Perfil:** trabalha remoto e faz pós-graduação à noite.
- **Comportamento:** começa o dia vendo o que vence hoje; se perde quando as demandas se acumulam.
- **Necessidades:** uma visão "Hoje" com o que está atrasado no topo; separar Trabalho de Estudos.

### Diego, estudante de tecnologia (21 anos)
- **Perfil:** cursa Sistemas de Informação e faz cursos online.
- **Comportamento:** gosta de ver o progresso e de arrastar cartões no Kanban.
- **Necessidades:** quadro de status, calendário de entregas e um número de "concluídas na semana" para se motivar.

### Marta, profissional autônoma (45 anos)
- **Perfil:** atende clientes e cuida da casa e da saúde da família.
- **Comportamento:** planeja a semana aos domingos, olhando o calendário.
- **Necessidades:** calendário mensal claro e categorias com cores (Pessoal, Saúde, Trabalho).

## 5. Jornadas

**Camila começa o dia**
1. Abre o Pauta pelo atalho da Área de Trabalho.
2. Cai na tela **Hoje**: vê 2 atrasadas em vermelho e 3 tarefas do dia.
3. Conclui a atrasada mais importante com um clique.
4. Cria uma tarefa nova para a reunião das 15h, categoria Trabalho, prioridade Alta.

**Diego acompanha a semana**
1. Abre o **Quadro** e arrasta "Estudar LINQ" de Pendente para Em andamento.
2. Ao terminar, arrasta para Finalizado; a data de conclusão é registrada.
3. No **Painel**, vê o gráfico de concluídas nos últimos 7 dias subir.

**Marta planeja o domingo**
1. Abre o **Calendário** do mês.
2. Clica no dia da consulta médica e cria a tarefa com a categoria Saúde.
3. Volta ao mês e confere a semana distribuída por cores.

## 6. Brainstorming de funcionalidades

| # | Funcionalidade | Persona principal |
|---|---|---|
| F1 | CRUD de tarefas (título, descrição, data/hora, status) | Todas |
| F2 | Prioridade (Alta/Média/Baixa) e categorias com cor | Camila, Marta |
| F3 | Tela **Hoje**: atrasadas + do dia + próximos dias | Camila |
| F4 | Lista com busca e filtros combináveis (status, prioridade, categoria, período) | Camila |
| F5 | Quadro Kanban com arrastar e soltar | Diego |
| F6 | Calendário mensal com criação pelo dia | Marta |
| F7 | Painel: taxa de conclusão, concluídas na semana, por categoria e prioridade | Diego |
| F8 | Data de conclusão automática (e limpa ao reabrir) | Diego |
| F9 | API documentada no Swagger | Recrutador / dev |
| F10 | Banco local SQLite com migrations + opção SQL Server | Dev |
| F11 | Atalho na Área de Trabalho | Todas |
| F12 | Tarefas recorrentes (diária/semanal) | Marta |
| F13 | Lembretes por notificação | Camila |
| F14 | Login e sincronização entre dispositivos | Todas |
| F15 | Exportar para CSV / iCal | Marta |

## 7. Revisão técnica, de negócio e de UX

Escala: esforço E (1 baixo – 3 alto), valor de negócio $ (1–3), valor de UX ♥ (1–3).

| # | E | $ | ♥ | Observação |
|---|---|---|---|---|
| F1 | 1 | 3 | 3 | Base do desafio original (API + Entity Framework) |
| F2 | 1 | 3 | 3 | Categoria como entidade com FK `SET NULL` |
| F3 | 1 | 3 | 3 | Filtro `atrasadas` e intervalo de datas na API |
| F4 | 1 | 2 | 2 | Filtros compostos em LINQ, traduzidos pelo EF |
| F5 | 2 | 2 | 3 | `PATCH /status` dedicado |
| F6 | 2 | 2 | 3 | Consulta por período (`de`/`ate`) |
| F7 | 2 | 3 | 2 | `GroupBy` no EF; relógio injetável (`TimeProvider`) para testes |
| F8 | 1 | 2 | 2 | Regra no domínio: `Tarefa.AlterarStatus` |
| F9 | 1 | 2 | 1 | Swashbuckle + comentários XML |
| F10 | 2 | 3 | 1 | Um `DbContext` por provedor, cada um com suas migrations |
| F11 | 1 | 1 | 3 | |
| F12 | 3 | 2 | 2 | |
| F13 | 3 | 2 | 3 | Exige serviço em segundo plano |
| F14 | 3 | 3 | 2 | |
| F15 | 1 | 1 | 2 | |

## 8. Sequenciador

| Onda | Funcionalidades | Resultado |
|---|---|---|
| **1: MVP** ✅ | F1, F2, F3, F8, F10 | Organizar e não perder prazos |
| **2: Visões** ✅ | F4, F5, F6 | Lista, quadro e calendário |
| **3: Acompanhamento** ✅ | F7, F9, F11 | Painel, API documentada e acesso com um clique |
| 4: Rotina | F12, F15 | Recorrência e exportação |
| 5: Conectado | F13, F14 | Lembretes, login e sincronização |

✅ = implementado nesta versão.

## 9. Canvas do MVP

| Bloco | Conteúdo |
|---|---|
| **Proposta do MVP** | Abrir o sistema e saber, em segundos, o que está atrasado e o que fazer hoje. |
| **Personas segmentadas** | Camila (rotina diária) |
| **Jornadas atendidas** | "Camila começa o dia" |
| **Funcionalidades** | CRUD, prioridade e categoria, tela Hoje, conclusão com data, banco pronto no primeiro uso |
| **Resultado esperado** | Nenhuma tarefa atrasada passa despercebida; criar uma tarefa em menos de 15 segundos. |
| **Métricas para validar** | Testes automatizados cobrindo filtros, regras de status e painel; tarefas atrasadas = 0 ao fim do dia. |
| **Custo e cronograma** | Uma pessoa desenvolvedora; stack gratuita (.NET 9, EF Core, SQLite/SQL Server, HTML/CSS/JS). |
