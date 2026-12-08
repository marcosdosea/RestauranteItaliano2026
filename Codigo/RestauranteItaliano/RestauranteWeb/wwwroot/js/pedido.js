"use strict";

/* ---------- Novo pedido (CS10) ----------
   Os itens do grupo escolhido chegam do servidor (PedidoController.GetItensPorGrupo)
   e aparecem numa tabela com DataTables. As quantidades ficam guardadas mesmo trocando
   de grupo; antes de enviar, uma janela (<dialog>) mostra o resumo para conferir. */

const formularioPedido = document.querySelector("[data-pedido]");

if (formularioPedido && window.jQuery) {
  const selectGrupo = formularioPedido.querySelector("#IdGrupoCardapio");
  const idRestaurante = formularioPedido.querySelector("#IdRestaurante")?.value ?? "";
  const areaItens = formularioPedido.querySelector("[data-area-itens]");
  const itensSelecionados = formularioPedido.querySelector("[data-itens-selecionados]");
  const dialogo = document.querySelector("[data-dialogo-pedido]");
  const resumoPedido = document.querySelector("[data-resumo-pedido]");
  const totalUnidades = document.querySelector("[data-total-unidades]");
  const reais = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });

  // quantidades por código do item; nomes para o resumo
  const quantidades = JSON.parse(formularioPedido.dataset.quantidades || "{}");
  const nomes = {};
  let tabela = null;
  let confirmado = false;

  const escapar = (texto) =>
    String(texto ?? "")
      .replaceAll("&", "&amp;")
      .replaceAll("<", "&lt;")
      .replaceAll(">", "&gt;")
      .replaceAll('"', "&quot;")
      .replaceAll("'", "&#39;");

  const criar = (tag, classe, texto) => {
    const elemento = document.createElement(tag);
    if (classe) elemento.className = classe;
    if (texto !== undefined) elemento.textContent = texto;
    return elemento;
  };

  const mostrarAviso = (texto) => {
    areaItens.replaceChildren(criar("p", "sem-resultado", texto));
  };

  const destruirTabela = () => {
    if (tabela) {
      tabela.destroy();
      tabela = null;
    }
  };

  const montarTabela = (itens) => {
    destruirTabela();
    const tabelaHtml = criar("table", "tabela-itens pedido-itens__tabela");
    tabelaHtml.innerHTML = `<caption class="visually-hidden">Itens do grupo escolhido, com a quantidade de cada um</caption>
      <thead><tr><th scope="col">Item</th><th scope="col">Preço</th><th scope="col">Quantidade</th></tr></thead><tbody></tbody>`;
    areaItens.replaceChildren(tabelaHtml);

    tabela = jQuery(tabelaHtml).DataTable({
      data: itens,
      pageLength: 5,
      lengthMenu: [5, 10],
      autoWidth: false,
      columns: [
        { data: "nome", render: (nome) => `<span class="tabela-itens__nome">${escapar(nome)}</span>` },
        {
          data: "preco",
          className: "tabela-itens__preco",
          render: (preco) => (preco === null || preco === undefined ? "—" : reais.format(preco)),
        },
        {
          data: "id",
          orderable: false,
          searchable: false,
          render: (id, tipo, item) =>
            `<input class="form-control pedido-itens__quantidade" type="number" min="0" step="1" inputmode="numeric"
              data-id="${id}" value="${quantidades[id] ?? 0}" aria-label="Quantidade de ${escapar(item.nome)}">`,
        },
      ],
      language: { url: formularioPedido.dataset.idioma },
    });
  };

  const carregarItens = (idGrupo) => {
    if (!idGrupo) {
      destruirTabela();
      mostrarAviso("Escolha um grupo do cardápio para ver os itens.");
      return;
    }

    const endereco = new URL(formularioPedido.dataset.urlItens, window.location.origin);
    endereco.searchParams.set("idRestaurante", idRestaurante);
    endereco.searchParams.set("idGrupoCardapio", idGrupo);

    fetch(endereco)
      .then((resposta) => {
        if (!resposta.ok) throw new Error(resposta.statusText);
        return resposta.json();
      })
      .then((itens) => {
        itens.forEach((item) => {
          nomes[item.id] = item.nome;
        });
        if (itens.length === 0) {
          destruirTabela();
          mostrarAviso("Nenhum item disponível neste grupo.");
          return;
        }
        montarTabela(itens);
      })
      .catch(() => mostrarAviso("Não foi possível carregar os itens. Tente de novo."));
  };

  // guarda a quantidade digitada, mesmo quando a página da tabela ou o grupo mudam
  areaItens.addEventListener("input", (evento) => {
    const campo = evento.target.closest(".pedido-itens__quantidade");
    if (!campo) return;
    quantidades[campo.dataset.id] = Math.max(0, Number.parseFloat(campo.value) || 0);
  });

  selectGrupo?.addEventListener("change", () => carregarItens(selectGrupo.value));
  if (selectGrupo?.value) carregarItens(selectGrupo.value);

  // antes de enviar: monta os campos escondidos e mostra o resumo para conferir
  formularioPedido.addEventListener("submit", (evento) => {
    if (confirmado) return;
    evento.preventDefault();

    // com o garçom faltando, o jQuery Validation mostra o erro no campo e o resumo não abre
    if (jQuery.fn.valid && !jQuery(formularioPedido).valid()) return;

    itensSelecionados.replaceChildren();
    resumoPedido.replaceChildren();

    let indice = 0;
    let total = 0;

    Object.entries(quantidades)
      .filter(([, quantidade]) => quantidade > 0)
      .forEach(([id, quantidade]) => {
        const linha = criar("li", "dialogo__item");
        linha.append(criar("span", "dialogo__nome", nomes[id] ?? `Item ${id}`), criar("strong", "dialogo__quantidade", String(quantidade)));
        resumoPedido.append(linha);

        for (const [campo, valor] of [["IdItemCardapio", id], ["Quantidade", quantidade]]) {
          const escondido = criar("input");
          escondido.type = "hidden";
          escondido.name = `Itens[${indice}].${campo}`;
          escondido.value = valor;
          itensSelecionados.append(escondido);
        }

        indice++;
        total += quantidade;
      });

    if (indice === 0) {
      resumoPedido.append(criar("li", "dialogo__item", "Nenhum item escolhido ainda."));
    }

    totalUnidades.textContent = String(total);
    dialogo.querySelector("[data-confirmar-pedido]").disabled = indice === 0;
    dialogo.showModal();
  });

  dialogo.querySelector("[data-fechar-dialogo]").addEventListener("click", () => dialogo.close());

  dialogo.querySelector("[data-confirmar-pedido]").addEventListener("click", () => {
    confirmado = true;
    dialogo.close();
    formularioPedido.requestSubmit();
  });
}
