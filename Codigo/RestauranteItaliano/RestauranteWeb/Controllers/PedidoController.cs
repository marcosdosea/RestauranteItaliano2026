using Core.DTO;
using Core.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestauranteWeb.Models;
using Microsoft.AspNetCore.Authorization;

namespace RestauranteWeb.Controllers
{
    [Authorize]
    public class PedidoController : Controller
    {
        private readonly IPedidoService pedidoService;
        private readonly IItemCardapioService itemCardapioService;
        private readonly IFuncionarioService funcionarioService;
        private readonly IGrupoCardapioService grupoCardapioService;

        public PedidoController(
            IPedidoService pedidoService,
            IItemCardapioService itemCardapioService,
            IFuncionarioService funcionarioService,
            IGrupoCardapioService grupoCardapioService)
        {
            this.pedidoService = pedidoService;
            this.itemCardapioService = itemCardapioService;
            this.funcionarioService = funcionarioService;
            this.grupoCardapioService = grupoCardapioService;
        }

        [HttpGet]
        public IActionResult Create(uint idAtendimento, uint idRestaurante)
        {
            if (idAtendimento == 0 ||
                !pedidoService.AtendimentoPodeReceberPedidos(idAtendimento))
            {
                TempData["Erro"] = "O atendimento não está ativo.";

                return RedirectToAction(
                    "Index",
                    "Atendimento",
                    new { idRestaurante });
            }

            var model = new RegistrarPedidoViewModel
            {
                IdAtendimento = idAtendimento,
                IdRestaurante = idRestaurante
            };

            CarregarDadosDaTela(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(RegistrarPedidoViewModel model)
        {
            model.Itens ??= [];

            if (ModelState.IsValid &&
                !pedidoService.AtendimentoPodeReceberPedidos(
                    model.IdAtendimento))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "O atendimento não está ativo.");
            }

            var itensSelecionados = model.Itens
                .Where(item => item.Quantidade > 0)
                .Select(item => new PedidoItemSolicitadoDTO
                {
                    IdItemCardapio = item.IdItemCardapio,
                    Quantidade = item.Quantidade
                })
                .ToList();

            if (itensSelecionados.Count == 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Informe a quantidade de pelo menos um item.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var idPedido = pedidoService.RegistrarPedido(
                        model.IdAtendimento,
                        model.IdGarcom!.Value,
                        itensSelecionados);

                    TempData["Mensagem"] =
                        $"Pedido {idPedido} registrado.";

                    return RedirectToAction(
                        nameof(Create),
                        new
                        {
                            idAtendimento = model.IdAtendimento,
                            idRestaurante = model.IdRestaurante
                        });
                }
                catch (ServiceException ex)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        ex.Message);
                }
            }

            CarregarGarcons(model);
            CarregarGrupos(model);

            return View(model);
        }

        private void CarregarDadosDaTela(RegistrarPedidoViewModel model)
        {
            CarregarGarcons(model);
            CarregarGrupos(model);
            CarregarItens(model);
        }

        private void CarregarGarcons(
            RegistrarPedidoViewModel model)
        {
            model.Garcons = new SelectList(
                funcionarioService.GetGarconsPorRestaurante(
                    model.IdRestaurante),
                "Id",
                "Nome",
                model.IdGarcom);
        }

        private void CarregarGrupos(RegistrarPedidoViewModel model)
        {
            var gruposDisponiveis = grupoCardapioService.GetAll()
                .Where(grupo => itemCardapioService.GetAll().Any(item =>
                    item.IdGrupoCardapio == grupo.Id &&
                    item.IdRestaurante == model.IdRestaurante &&
                    item.Ativo == 1 &&
                    item.Disponivel == "1"))
                .OrderBy(grupo => grupo.Nome)
                .ToList();

            model.GruposCardapio = new SelectList(
                gruposDisponiveis,
                "Id",
                "Nome",
                model.IdGrupoCardapio);
        }
        private void CarregarItens(RegistrarPedidoViewModel model)
        {
            var quantidadesInformadas = model.Itens
                .GroupBy(item => item.IdItemCardapio)
                .ToDictionary(grupo => grupo.Key, grupo => grupo.First().Quantidade);

            if (model.IdGrupoCardapio == null || model.IdGrupoCardapio == 0)
            {
                model.Itens = [];
                return;
            }

            model.Itens = itemCardapioService.GetAll()
                .Where(item =>
                    item.IdRestaurante == model.IdRestaurante &&
                    item.IdGrupoCardapio == model.IdGrupoCardapio &&
                    item.Ativo == 1 &&
                    item.Disponivel == "1")
                .OrderBy(item => item.Nome)
                .Select(item => new ItemPedidoViewModel
                {
                    IdItemCardapio = item.Id,
                    Nome = item.Nome,
                    Preco = item.Preco,
                    Quantidade = quantidadesInformadas.GetValueOrDefault(item.Id)
                })
                .ToList();
        }
        [HttpGet]
        public IActionResult GetItensPorGrupo(uint idRestaurante, uint idGrupoCardapio)
        {
            var itens = itemCardapioService.GetAll()
                .Where(item =>
                    item.IdRestaurante == idRestaurante &&
                    item.IdGrupoCardapio == idGrupoCardapio &&
                    item.Ativo == 1 &&
                    item.Disponivel == "1")
                .OrderBy(item => item.Nome)
                .Select(item => new
                {
                    id = item.Id,
                    nome = item.Nome,
                    preco = item.Preco
                })
                .ToList();

            return Json(itens);
        }
    }
}