using Core.Service;
using Microsoft.AspNetCore.Mvc;
using RestauranteWeb.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;

namespace RestauranteWeb.Controllers
{
    [Authorize]
    public class AtendimentoController : Controller
    {
        private readonly IAtendimentoService atendimentoService;
        private readonly IRestauranteService restauranteService;

        public AtendimentoController(IAtendimentoService atendimentoService, IRestauranteService restauranteService)
        {
            this.atendimentoService = atendimentoService;
            this.restauranteService = restauranteService;
        }

        // GET: Atendimento
        [HttpGet]
        public IActionResult Index(uint? idRestaurante)
        {
            var model = new AtendimentoViewModel
            {
                IdRestaurante = idRestaurante,
                Restaurantes = new SelectList(
                    restauranteService.GetAll(),
                    "Id", "Nome", idRestaurante)
            };

            if (idRestaurante.HasValue)
            {
                model.Mesas = atendimentoService.GetMapaMesas(idRestaurante.Value)
                    .Select(m => new MesaAtendimentoViewModel
                    {
                        IdMesa = m.IdMesa,
                        Identificacao = m.Identificacao,
                        Ocupada = m.Ocupada,
                        InicioAtendimento = m.InicioAtendimento,
                        IdAtendimento = m.IdAtendimento
                    })
                    .ToList();
            }

            return View(model);
        }

        // POST: Atendimento/Iniciar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Iniciar(int idMesa, uint idRestaurante)
        {
            try
            {
                atendimentoService.Iniciar(idMesa, idRestaurante);
                TempData["Mensagem"] = "Atendimento iniciado.";
            }
            catch (ServiceException ex)
            {
                TempData["Erro"] = ex.Message;
            }
            return RedirectToAction(nameof(Index), new { idRestaurante });
        }

        // POST: Atendimento/Finalizar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Finalizar(uint idAtendimento, uint idRestaurante)
        {
            try
            {
                atendimentoService.Finalizar(idAtendimento);
                TempData["Mensagem"] = "Atendimento finalizado. A mesa está livre.";
            }
            catch (ServiceException ex)
            {
                // volta para a conta, onde dá para ver o que ainda falta
                TempData["Erro"] = ex.Message;
                return RedirectToAction(nameof(PagamentoController.Index), "Pagamento", new { idAtendimento });
            }
            return RedirectToAction(nameof(Index), new { idRestaurante });
        }
    }
}
