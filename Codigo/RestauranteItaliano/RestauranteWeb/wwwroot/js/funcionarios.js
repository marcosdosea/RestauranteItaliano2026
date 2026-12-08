"use strict";

/* ---------- Funcionários: tabela com DataTables ----------
   A busca, a ordenação e a paginação são feitas no servidor
   (FuncionarioController.GetDataPage), como no projeto Biblioteca do professor.
   As colunas seguem a ordem que o FuncionarioService usa para ordenar:
   0 código, 1 nome, 2 CPF, 3 função e 4 restaurante. */

const tabelaFuncionarios = document.querySelector("#tabela-funcionarios");

if (tabelaFuncionarios && window.jQuery) {
  const campoBusca = document.querySelector("[data-busca-funcionarios]");
  const resumo = document.querySelector("[data-resumo-funcionarios]");

  // endereços das ações, vindos da view (Url.Action)
  const url = {
    pagina: tabelaFuncionarios.dataset.url,
    detalhes: tabelaFuncionarios.dataset.urlDetalhes,
    editar: tabelaFuncionarios.dataset.urlEditar,
    excluir: tabelaFuncionarios.dataset.urlExcluir,
  };

  // os textos vêm do banco: escapa antes de montar o HTML de cada linha
  const escapar = (texto) =>
    String(texto ?? "")
      .replaceAll("&", "&amp;")
      .replaceAll("<", "&lt;")
      .replaceAll(">", "&gt;")
      .replaceAll('"', "&quot;")
      .replaceAll("'", "&#39;");

  // o CPF fica guardado só com números; na tabela aparece com pontos e traço
  const formatarCpf = (cpf) =>
    /^\d{11}$/.test(cpf ?? "") ? cpf.replace(/(\d{3})(\d{3})(\d{3})(\d{2})/, "$1.$2.$3-$4") : escapar(cpf);

  const colunaNome = (nome, tipo, funcionario) =>
    `<a class="tabela-itens__link" href="${url.detalhes}/${funcionario.id}"><span class="tabela-itens__nome">${escapar(nome)}</span></a>`;

  const colunaAcoes = (dados, tipo, funcionario) => {
    const nome = escapar(funcionario.nome);
    return `<menu class="tabela-itens__acoes u-lista-limpa">
        <li><a class="acao" href="${url.editar}/${funcionario.id}" aria-label="Editar ${nome}">Editar</a></li>
        <li><a class="acao acao--perigo" href="${url.excluir}/${funcionario.id}" aria-label="Excluir ${nome}">Excluir</a></li>
      </menu>`;
  };

  const tabela = jQuery(tabelaFuncionarios).DataTable({
    processing: true,
    serverSide: true,
    orderMulti: false,
    pageLength: 10,
    lengthMenu: [
      [10, 25, 50],
      [10, 25, 50],
    ],
    order: [[1, "asc"]],
    autoWidth: false,
    // a busca fica fora da tabela, no visual do sistema
    layout: {
      topStart: null,
      topEnd: null,
      bottomStart: ["info", "pageLength"],
      bottomEnd: "paging",
    },
    ajax: { url: url.pagina, type: "POST", datatype: "json" },
    rowId: (funcionario) => `funcionario-${funcionario.id}`,
    columns: [
      { data: "id", name: "Código", className: "tabela-itens__codigo" },
      {
        data: "nome",
        name: "Nome",
        cellType: "th",
        createdCell: (celula) => celula.setAttribute("scope", "row"),
        render: colunaNome,
      },
      { data: "cpf", name: "CPF", render: formatarCpf },
      { data: "nomeTipoFuncionario", name: "Função", render: escapar },
      { data: "nomeRestaurante", name: "Restaurante", render: escapar },
      { data: null, name: "Ações", orderable: false, searchable: false, className: "tabela-itens__coluna-acoes", render: colunaAcoes },
    ],
    language: {
      url: tabelaFuncionarios.dataset.idioma,
      info: "Mostrando de _START_ até _END_ de _TOTAL_ funcionários",
      infoEmpty: "Nenhum funcionário para mostrar",
      infoFiltered: "(filtrados de _MAX_ funcionários)",
      lengthMenu: "_MENU_ funcionários por página",
      emptyTable: "Nenhum funcionário cadastrado ainda.",
      zeroRecords: "Nenhum funcionário encontrado. Confira a busca.",
      aria: {
        orderable: ": ordenar",
        orderableReverse: ": inverter a ordenação",
        orderableRemove: ": remover a ordenação",
      },
    },
  });

  tabela.on("xhr", (evento, configuracao, resposta) => {
    if (!resposta || !resumo) return;
    const total = resposta.recordsTotal;
    resumo.textContent =
      total === 0
        ? "Nenhum funcionário cadastrado ainda."
        : `${total} ${total === 1 ? "funcionário cadastrado" : "funcionários cadastrados"}`;
  });

  // busca enquanto digita, com uma pequena espera para não consultar a cada tecla
  let espera;
  campoBusca?.addEventListener("input", () => {
    clearTimeout(espera);
    espera = setTimeout(() => tabela.search(campoBusca.value).draw(), 300);
  });
}
