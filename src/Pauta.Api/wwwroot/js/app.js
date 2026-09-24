"use strict";

const app = document.getElementById("app");
const modal = document.getElementById("modal");
const form = document.getElementById("formTarefa");

const STATUS = { Pendente: "Pendente", EmAndamento: "Em andamento", Finalizado: "Finalizado" };
const PRIORIDADE = { Alta: "Alta", Media: "Média", Baixa: "Baixa" };
let categorias = [];

// ---------- Utilidades ----------

const esc = (v) => String(v ?? "").replace(/[&<>"']/g, (c) =>
  ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));

async function api(caminho, opcoes = {}) {
  const resposta = await fetch(caminho, {
    method: opcoes.method || "GET",
    headers: opcoes.body ? { "Content-Type": "application/json" } : {},
    body: opcoes.body ? JSON.stringify(opcoes.body) : undefined,
  });
  if (resposta.status === 204) return null;
  const dados = await resposta.json().catch(() => null);
  if (!resposta.ok) {
    const erro = new Error(dados?.title || `Erro ${resposta.status}`);
    erro.status = resposta.status;
    erro.campos = dados?.errors || {};
    throw erro;
  }
  return dados;
}

let temporizador;
function avisar(mensagem, tipo = "") {
  const aviso = document.getElementById("aviso");
  aviso.textContent = mensagem;
  aviso.className = `aviso visivel ${tipo}`;
  clearTimeout(temporizador);
  temporizador = setTimeout(() => aviso.classList.remove("visivel"), 2800);
}

// Datas da API chegam sem fuso ("2026-09-24T09:00:00") e são tratadas como horário local.
const paraData = (texto) => new Date(texto);
const inicioDoDia = (d) => new Date(d.getFullYear(), d.getMonth(), d.getDate());
const somarDias = (d, n) => new Date(d.getFullYear(), d.getMonth(), d.getDate() + n);
const iso = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
const hora = (d) => d.toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" });

function quando(texto) {
  const d = paraData(texto);
  const dias = Math.round((inicioDoDia(d) - inicioDoDia(new Date())) / 86400000);
  const rotulo = dias === 0 ? "Hoje" : dias === 1 ? "Amanhã" : dias === -1 ? "Ontem"
    : d.toLocaleDateString("pt-BR", { weekday: "short", day: "2-digit", month: "short" });
  return `${rotulo} · ${hora(d)}`;
}

function paraCampoData(texto) {
  const d = paraData(texto);
  return `${iso(d)}T${String(d.getHours()).padStart(2, "0")}:${String(d.getMinutes()).padStart(2, "0")}`;
}

async function carregarCategorias() {
  categorias = await api("/api/categorias");
  form.categoriaId.innerHTML = `<option value="">Sem categoria</option>` +
    categorias.map((c) => `<option value="${c.id}">${esc(c.nome)}</option>`).join("");
}

// ---------- Cartão de tarefa ----------

function cartao(t, { arrastavel = false } = {}) {
  const feito = t.status === "Finalizado";
  return `
    <article class="tarefa ${feito ? "finalizada" : ""}" data-id="${t.id}" style="--cor:${esc(t.categoria?.cor || "")}"
      ${arrastavel ? `draggable="true"` : ""} tabindex="0" aria-label="${esc(t.titulo)}">
      ${arrastavel ? "" : `<button class="check ${feito ? "feito" : ""}" data-concluir="${t.id}" data-status="${t.status}"
        aria-label="${feito ? "Reabrir" : "Concluir"} ${esc(t.titulo)}">✓</button>`}
      <div>
        <div class="titulo">${esc(t.titulo)}</div>
        ${t.descricao ? `<div class="descricao">${esc(t.descricao)}</div>` : ""}
        <div class="meta">
          <span class="${t.atrasada ? "atrasada" : ""}">${t.atrasada ? "⚠ " : "🕒 "}${quando(t.data)}</span>
          ${t.categoria ? `<span class="etiqueta" style="--cor:${esc(t.categoria.cor)}"><i></i>${esc(t.categoria.nome)}</span>` : ""}
          ${!arrastavel && t.status === "EmAndamento" ? `<span class="etiqueta">Em andamento</span>` : ""}
        </div>
      </div>
      <span class="prioridade ${t.prioridade}">${PRIORIDADE[t.prioridade]}</span>
    </article>`;
}

function lista(tarefas, vazio = "Nada por aqui.") {
  return tarefas.length ? `<div class="lista">${tarefas.map((t) => cartao(t)).join("")}</div>` : `<p class="vazio">${vazio}</p>`;
}

// Cliques nos cartões: concluir/reabrir pelo círculo, editar pelo resto do cartão.
app.addEventListener("click", async (e) => {
  const check = e.target.closest("[data-concluir]");
  if (check) {
    e.stopPropagation();
    const novo = check.dataset.status === "Finalizado" ? "Pendente" : "Finalizado";
    await api(`/api/tarefas/${check.dataset.concluir}/status`, { method: "PATCH", body: { status: novo } });
    avisar(novo === "Finalizado" ? "Tarefa concluída! 🎉" : "Tarefa reaberta.");
    navegar();
    return;
  }
  const alvo = e.target.closest(".tarefa[data-id], .evento[data-id]");
  if (alvo) {
    e.stopPropagation();
    abrirModal(await api(`/api/tarefas/${alvo.dataset.id}`));
  }
});
app.addEventListener("keydown", (e) => {
  if (e.key === "Enter" && e.target.matches(".tarefa[data-id]")) e.target.click();
});

// ---------- Modal de tarefa ----------

let tarefaAtual = null;

function abrirModal(tarefa = null, { data } = {}) {
  tarefaAtual = tarefa;
  form.reset();
  form.querySelectorAll(".erro").forEach((el) => (el.textContent = ""));
  document.getElementById("modalTitulo").textContent = tarefa ? "Editar tarefa" : "Nova tarefa";
  document.getElementById("excluirTarefa").hidden = !tarefa;

  const padrao = data || new Date(Date.now() + 3600000);
  if (!data) padrao.setMinutes(0, 0, 0);
  form.titulo.value = tarefa?.titulo || "";
  form.descricao.value = tarefa?.descricao || "";
  form.data.value = tarefa ? paraCampoData(tarefa.data) : paraCampoData(padrao);
  form.categoriaId.value = tarefa?.categoria?.id ?? "";
  form.status.value = tarefa?.status || "Pendente";
  form.querySelector(`[name=prioridade][value="${tarefa?.prioridade || "Media"}"]`).checked = true;

  modal.showModal();
  form.titulo.focus();
}

form.addEventListener("submit", async (e) => {
  e.preventDefault();
  const dados = new FormData(form);
  const corpo = {
    titulo: dados.get("titulo"),
    descricao: dados.get("descricao"),
    data: dados.get("data") ? `${dados.get("data")}:00` : null,
    categoriaId: dados.get("categoriaId") ? Number(dados.get("categoriaId")) : null,
    status: dados.get("status"),
    prioridade: dados.get("prioridade"),
  };
  const botao = document.getElementById("salvarTarefa");
  botao.disabled = true;
  try {
    await api(tarefaAtual ? `/api/tarefas/${tarefaAtual.id}` : "/api/tarefas", { method: tarefaAtual ? "PUT" : "POST", body: corpo });
    modal.close();
    avisar(tarefaAtual ? "Tarefa atualizada." : "Tarefa criada!");
    navegar();
  } catch (erro) {
    form.querySelectorAll(".erro").forEach((el) => (el.textContent = ""));
    for (const [campo, msgs] of Object.entries(erro.campos)) {
      const alvo = form.querySelector(`[data-erro="${campo.toLowerCase().replace(/^\$\./, "")}"]`);
      if (alvo) alvo.textContent = msgs.join(" ");
    }
    if (!Object.keys(erro.campos).length) avisar(erro.message, "erro");
  } finally {
    botao.disabled = false;
  }
});

document.getElementById("excluirTarefa").addEventListener("click", async () => {
  if (!tarefaAtual || !confirm(`Excluir "${tarefaAtual.titulo}"?`)) return;
  await api(`/api/tarefas/${tarefaAtual.id}`, { method: "DELETE" });
  modal.close();
  avisar("Tarefa excluída.");
  navegar();
});

modal.querySelectorAll("[data-fechar]").forEach((b) => b.addEventListener("click", () => modal.close()));
modal.addEventListener("click", (e) => { if (e.target === modal) modal.close(); });
document.getElementById("novaTarefa").addEventListener("click", () => abrirModal());

// ---------- Hoje ----------

async function telaHoje() {
  const hoje = new Date();
  const [atrasadas, doDia, proximas, painel] = await Promise.all([
    api("/api/tarefas?atrasadas=true"),
    api(`/api/tarefas?de=${iso(hoje)}&ate=${iso(hoje)}`),
    api(`/api/tarefas?de=${iso(somarDias(hoje, 1))}&ate=${iso(somarDias(hoje, 7))}`),
    api("/api/painel"),
  ]);
  const idsAtrasadas = new Set(atrasadas.map((t) => t.id));
  const hojeRestantes = doDia.filter((t) => !idsAtrasadas.has(t.id));
  const abertasProximas = proximas.filter((t) => t.status !== "Finalizado");
  const saudacao = hoje.getHours() < 12 ? "Bom dia" : hoje.getHours() < 18 ? "Boa tarde" : "Boa noite";

  app.innerHTML = `
    <div class="cabecalho">
      <div>
        <h1>${saudacao}! ☀️</h1>
        <p>${hoje.toLocaleDateString("pt-BR", { weekday: "long", day: "numeric", month: "long" })}</p>
      </div>
    </div>
    <div class="resumo-dia">
      <div class="numero ${atrasadas.length ? "alerta" : "ok"}"><span>Atrasadas</span><b>${atrasadas.length}</b></div>
      <div class="numero"><span>Para hoje</span><b>${painel.paraHoje}</b></div>
      <div class="numero"><span>Em andamento</span><b>${painel.emAndamento}</b></div>
      <div class="numero ok"><span>Concluídas na semana</span><b>${painel.concluidasNaSemana}</b></div>
    </div>
    ${atrasadas.length ? `<section class="secao"><h2>⚠️ Atrasadas <small>${atrasadas.length}</small></h2>${lista(atrasadas)}</section>` : ""}
    <section class="secao"><h2>Hoje <small>${hojeRestantes.length}</small></h2>${lista(hojeRestantes, "Nada marcado para hoje. Aproveite! 🌿")}</section>
    <section class="secao"><h2>Próximos 7 dias <small>${abertasProximas.length}</small></h2>${lista(abertasProximas, "Semana livre por enquanto.")}</section>`;
}

// ---------- Tarefas (lista com filtros e categorias) ----------

async function telaTarefas(parametros) {
  const f = Object.fromEntries(parametros);
  app.innerHTML = `
    <div class="cabecalho">
      <div><h1>Tarefas</h1><p>Busque e filtre por status, prioridade, categoria e período.</p></div>
    </div>
    <form class="filtros" id="filtros">
      <label class="campo busca">Buscar <input name="busca" type="search" placeholder="Título ou descrição" value="${esc(f.busca)}"></label>
      <label class="campo">Status
        <select name="status"><option value="">Todos</option>
          ${Object.entries(STATUS).map(([v, t]) => `<option value="${v}" ${f.status === v ? "selected" : ""}>${t}</option>`).join("")}
        </select></label>
      <label class="campo">Prioridade
        <select name="prioridade"><option value="">Todas</option>
          ${Object.entries(PRIORIDADE).map(([v, t]) => `<option value="${v}" ${f.prioridade === v ? "selected" : ""}>${t}</option>`).join("")}
        </select></label>
      <label class="campo">Categoria
        <select name="categoriaId"><option value="">Todas</option>
          ${categorias.map((c) => `<option value="${c.id}" ${f.categoriaId === String(c.id) ? "selected" : ""}>${esc(c.nome)}</option>`).join("")}
        </select></label>
      <label class="campo">De <input name="de" type="date" value="${esc(f.de)}"></label>
      <label class="campo">Ordenar
        <select name="ordem">
          ${[["data", "Data"], ["prioridade", "Prioridade"], ["titulo", "Título"], ["criacao", "Mais recentes"]]
            .map(([v, t]) => `<option value="${v}" ${(f.ordem || "data") === v ? "selected" : ""}>${t}</option>`).join("")}
        </select></label>
    </form>
    <p class="meta" id="contador"></p>
    <div id="resultado"><p class="carregando">Carregando…</p></div>
    <section class="bloco" style="margin-top:2rem">
      <h2>Categorias</h2>
      <ul class="categorias" id="listaCategorias"></ul>
      <form class="nova-categoria" id="novaCategoria">
        <input name="nome" maxlength="30" placeholder="Nova categoria" required aria-label="Nome da categoria">
        <input name="cor" type="color" value="#8b5cf6" aria-label="Cor da categoria">
        <button class="botao">Adicionar</button>
      </form>
    </section>`;

  const filtros = document.getElementById("filtros");
  const carregar = async () => {
    const dados = new URLSearchParams();
    for (const [k, v] of new FormData(filtros)) if (v) dados.set(k, v);
    history.replaceState(null, "", `#/tarefas?${dados}`);
    const tarefas = await api(`/api/tarefas?${dados}`);
    document.getElementById("contador").textContent = `${tarefas.length} ${tarefas.length === 1 ? "tarefa" : "tarefas"}`;
    document.getElementById("resultado").innerHTML = lista(tarefas, "Nenhuma tarefa com esses filtros.");
  };
  let espera;
  filtros.addEventListener("input", () => { clearTimeout(espera); espera = setTimeout(carregar, 250); });
  filtros.addEventListener("submit", (e) => { e.preventDefault(); carregar(); });

  const desenharCategorias = () => {
    document.getElementById("listaCategorias").innerHTML = `<ul>${categorias.map((c) => `
      <li><span class="etiqueta" style="--cor:${esc(c.cor)}"><i></i>${esc(c.nome)}</span>
        <span class="meta" style="margin:0">${c.pendentes} abertas · ${c.tarefas} no total</span>
        <button class="botao pequeno perigo" data-excluir-categoria="${c.id}" aria-label="Excluir categoria ${esc(c.nome)}">Excluir</button></li>`).join("")}</ul>`;
  };
  desenharCategorias();

  document.getElementById("listaCategorias").addEventListener("click", async (e) => {
    const botao = e.target.closest("[data-excluir-categoria]");
    if (!botao) return;
    const categoria = categorias.find((c) => c.id === Number(botao.dataset.excluirCategoria));
    if (!confirm(`Excluir a categoria "${categoria.nome}"? As tarefas dela ficam sem categoria.`)) return;
    await api(`/api/categorias/${categoria.id}`, { method: "DELETE" });
    await carregarCategorias();
    avisar("Categoria excluída.");
    telaTarefas(new URLSearchParams(location.hash.split("?")[1] || ""));
  });

  const nova = document.getElementById("novaCategoria");
  nova.addEventListener("submit", async (e) => {
    e.preventDefault();
    try {
      await api("/api/categorias", { method: "POST", body: Object.fromEntries(new FormData(nova)) });
      await carregarCategorias();
      avisar("Categoria criada!");
      telaTarefas(new URLSearchParams(location.hash.split("?")[1] || ""));
    } catch (erro) {
      avisar(erro.message, "erro");
    }
  });

  await carregar();
}

// ---------- Quadro Kanban ----------

async function telaQuadro() {
  const tarefas = await api("/api/tarefas?ordem=prioridade");
  app.innerHTML = `
    <div class="cabecalho">
      <div><h1>Quadro</h1><p>Arraste os cartões entre as colunas para mudar o status.</p></div>
    </div>
    <div class="quadro">
      ${Object.entries(STATUS).map(([status, titulo]) => {
        const daColuna = tarefas.filter((t) => t.status === status);
        return `<section class="coluna" data-coluna="${status}" aria-label="${titulo}">
          <header>${titulo} <small>${daColuna.length}</small></header>
          <div class="lista">${daColuna.map((t) => cartao(t, { arrastavel: true })).join("") || `<p class="vazio">Solte um cartão aqui</p>`}</div>
        </section>`;
      }).join("")}
    </div>`;

  let arrastado = null;
  app.querySelectorAll(".tarefa[draggable]").forEach((el) => {
    el.addEventListener("dragstart", (e) => { arrastado = el; el.classList.add("arrastando"); e.dataTransfer.setData("text/plain", el.dataset.id); });
    el.addEventListener("dragend", () => el.classList.remove("arrastando"));
  });
  app.querySelectorAll("[data-coluna]").forEach((coluna) => {
    coluna.addEventListener("dragover", (e) => { e.preventDefault(); coluna.classList.add("alvo"); });
    coluna.addEventListener("dragleave", (e) => { if (!coluna.contains(e.relatedTarget)) coluna.classList.remove("alvo"); });
    coluna.addEventListener("drop", async (e) => {
      e.preventDefault();
      coluna.classList.remove("alvo");
      const id = e.dataTransfer.getData("text/plain") || arrastado?.dataset.id;
      const origem = arrastado?.closest("[data-coluna]")?.dataset.coluna;
      if (!id || origem === coluna.dataset.coluna) return;
      await api(`/api/tarefas/${id}/status`, { method: "PATCH", body: { status: coluna.dataset.coluna } });
      avisar(`Movida para "${STATUS[coluna.dataset.coluna]}".`);
      telaQuadro();
    });
  });
}

// ---------- Calendário ----------

async function telaCalendario(parametros) {
  const [ano, mes] = (parametros.get("mes") || iso(new Date()).slice(0, 7)).split("-").map(Number);
  const primeiro = new Date(ano, mes - 1, 1);
  const inicio = somarDias(primeiro, -primeiro.getDay());
  const dias = Array.from({ length: 42 }, (_, i) => somarDias(inicio, i));
  const tarefas = await api(`/api/tarefas?de=${iso(dias[0])}&ate=${iso(dias.at(-1))}`);
  const porDia = Map.groupBy ? Map.groupBy(tarefas, (t) => iso(paraData(t.data)))
    : tarefas.reduce((m, t) => m.set(iso(paraData(t.data)), [...(m.get(iso(paraData(t.data))) || []), t]), new Map());
  const hojeIso = iso(new Date());
  const mesTexto = primeiro.toLocaleDateString("pt-BR", { month: "long", year: "numeric" }).replace(/^./, (c) => c.toUpperCase());
  const navegarMes = (n) => iso(new Date(ano, mes - 1 + n, 1)).slice(0, 7);

  app.innerHTML = `
    <div class="cabecalho">
      <div><h1>Calendário</h1><p>Clique num dia para criar uma tarefa nele.</p></div>
      <div class="navegacao">
        <a class="botao" href="#/calendario?mes=${navegarMes(-1)}" aria-label="Mês anterior">‹</a>
        <strong>${mesTexto}</strong>
        <a class="botao" href="#/calendario?mes=${navegarMes(1)}" aria-label="Próximo mês">›</a>
        <a class="botao" href="#/calendario">Hoje</a>
      </div>
    </div>
    <div class="calendario">
      <div class="semana">${["Dom", "Seg", "Ter", "Qua", "Qui", "Sex", "Sáb"].map((d) => `<div class="dia-semana">${d}</div>`).join("")}</div>
      <div class="semana">
        ${dias.map((d) => {
          const doDia = porDia.get(iso(d)) || [];
          return `<button type="button" class="dia ${d.getMonth() !== mes - 1 ? "fora" : ""} ${iso(d) === hojeIso ? "hoje" : ""} ${doDia.length ? "tem-tarefas" : ""}" data-dia="${iso(d)}"
            aria-label="${d.toLocaleDateString("pt-BR", { day: "numeric", month: "long" })}, ${doDia.length} tarefas">
            <span class="n">${d.getDate()}</span>
            ${doDia.slice(0, 3).map((t) => `<span class="evento ${t.status === "Finalizado" ? "feito" : ""}" data-id="${t.id}" style="--cor:${esc(t.categoria?.cor || "")}" title="${esc(t.titulo)}">${hora(paraData(t.data))} ${esc(t.titulo)}</span>`).join("")}
            ${doDia.length > 3 ? `<span class="mais">+${doDia.length - 3} mais</span>` : ""}
          </button>`;
        }).join("")}
      </div>
    </div>`;

  app.querySelectorAll("[data-dia]").forEach((botao) => botao.addEventListener("click", (e) => {
    if (e.target.closest(".evento")) return;
    const [a, m, d] = botao.dataset.dia.split("-").map(Number);
    abrirModal(null, { data: new Date(a, m - 1, d, 9, 0) });
  }));
}

// ---------- Painel ----------

async function telaPainel() {
  const p = await api("/api/painel");
  const maxDia = Math.max(1, ...p.conclusoesUltimosDias.map((d) => d.concluidas));
  const maxCategoria = Math.max(1, ...p.porCategoria.map((c) => c.abertas));
  const maxPrioridade = Math.max(1, ...p.porPrioridade.map((c) => c.abertas));
  const circunferencia = 2 * Math.PI * 52;
  const coresPrioridade = { Alta: "var(--perigo)", Media: "var(--alerta)", Baixa: "var(--texto-suave)" };

  app.innerHTML = `
    <div class="cabecalho">
      <div><h1>Painel</h1><p>Como anda a sua produtividade.</p></div>
    </div>
    <div class="indicadores">
      <div class="numero"><span>Total de tarefas</span><b>${p.total}</b></div>
      <div class="numero ${p.atrasadas ? "alerta" : "ok"}"><span>Atrasadas</span><b>${p.atrasadas}</b></div>
      <div class="numero"><span>Próximos 7 dias</span><b>${p.proximosSeteDias}</b></div>
      <div class="numero ok"><span>Concluídas na semana</span><b>${p.concluidasNaSemana}</b></div>
    </div>
    <div class="graficos">
      <section class="bloco">
        <h2>Concluídas nos últimos 7 dias</h2>
        <div class="colunas">
          ${p.conclusoesUltimosDias.map((d) => {
            const dia = new Date(`${d.dia}T00:00:00`);
            return `<div><b>${d.concluidas}</b><i style="height:${(d.concluidas / maxDia) * 100}%"></i>${dia.toLocaleDateString("pt-BR", { weekday: "short" }).replace(".", "")}</div>`;
          }).join("")}
        </div>
      </section>
      <section class="bloco">
        <h2>Taxa de conclusão</h2>
        <div class="anel">
          <svg viewBox="0 0 120 120" aria-hidden="true">
            <circle cx="60" cy="60" r="52" fill="none" stroke="var(--superficie-2)" stroke-width="14"/>
            <circle cx="60" cy="60" r="52" fill="none" stroke="var(--sucesso)" stroke-width="14" stroke-linecap="round"
              stroke-dasharray="${(p.taxaConclusao / 100) * circunferencia} ${circunferencia}"/>
          </svg>
          <p><b>${p.taxaConclusao.toLocaleString("pt-BR")}%</b>${p.finalizadas} de ${p.total} tarefas finalizadas<br>${p.pendentes} pendentes · ${p.emAndamento} em andamento</p>
        </div>
      </section>
      <section class="bloco">
        <h2>Abertas por categoria</h2>
        <div class="barras">
          ${p.porCategoria.map((c) => `<div class="barra" style="--cor:${esc(c.cor)}"><span>${esc(c.categoria)}</span><span class="trilho"><span style="width:${(c.abertas / maxCategoria) * 100}%"></span></span><span class="valor">${c.abertas}</span></div>`).join("") || `<p class="vazio">Sem categorias em uso.</p>`}
        </div>
      </section>
      <section class="bloco">
        <h2>Abertas por prioridade</h2>
        <div class="barras">
          ${p.porPrioridade.map((c) => `<div class="barra" style="--cor:${coresPrioridade[c.prioridade]}"><span>${PRIORIDADE[c.prioridade]}</span><span class="trilho"><span style="width:${(c.abertas / maxPrioridade) * 100}%"></span></span><span class="valor">${c.abertas}</span></div>`).join("")}
        </div>
      </section>
    </div>`;
}

// ---------- Rotas ----------

const rotas = {
  "/": [telaHoje, "hoje"],
  "/tarefas": [telaTarefas, "tarefas"],
  "/quadro": [telaQuadro, "quadro"],
  "/calendario": [telaCalendario, "calendario"],
  "/painel": [telaPainel, "painel"],
};

async function navegar() {
  const [caminho, busca = ""] = (location.hash.slice(1) || "/").split("?");
  const [tela, nome] = rotas[caminho] || rotas["/"];
  document.querySelectorAll(".menu a").forEach((a) => a.classList.toggle("ativo", a.dataset.rota === nome));
  try {
    await tela(new URLSearchParams(busca));
  } catch (erro) {
    app.innerHTML = `<p class="vazio">Não foi possível carregar: ${esc(erro.message)}</p>`;
  }
}

window.addEventListener("hashchange", () => { window.scrollTo(0, 0); navegar(); });
carregarCategorias().then(navegar);
