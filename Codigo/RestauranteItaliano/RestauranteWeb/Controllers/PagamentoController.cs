using System.Globalization;
using System.Net.Mail;
using Core.DTO;
using Core.Service;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestauranteWeb.Helpers;
using RestauranteWeb.Mapper;
using RestauranteWeb.Models;
using Microsoft.AspNetCore.Authorization;

namespace RestauranteWeb.Controllers
{
    /// <summary>
    /// CS11 – Fazer pagamento de um atendimento: mostra a conta da mesa, registra
    /// pagamentos parciais ou totais e envia o recibo por e-mail quando o cliente pede.
    /// </summary>
    [Authorize]
    public class PagamentoController : Controller
    {
        private static readonly CultureInfo CulturaBrasil = CultureInfo.GetCultureInfo("pt-BR");

        private readonly IPagamentoService pagamentoService;
        private readonly IFormaPagamentoService formaPagamentoService;
        private readonly IEmailSender emailSender;
        private readonly ILogger<PagamentoController> logger;

        public PagamentoController(
            IPagamentoService pagamentoService,
            IFormaPagamentoService formaPagamentoService,
            IEmailSender emailSender,
            ILogger<PagamentoController> logger)
        {
            this.pagamentoService = pagamentoService;
            this.formaPagamentoService = formaPagamentoService;
            this.emailSender = emailSender;
            this.logger = logger;
        }

        // GET: Pagamento?idAtendimento=5
        [HttpGet]
        public IActionResult Index(uint? idAtendimento)
        {
            // a conta é aberta a partir de uma mesa ocupada do mapa do salão
            if (idAtendimento is null or 0)
            {
                return RedirectToAction(nameof(AtendimentoController.Index), "Atendimento");
            }

            var conta = pagamentoService.GetConta(idAtendimento.Value);
            if (conta == null)
            {
                return NotFound();
            }

            // o valor já vem preenchido com o que falta pagar
            var novo = new PagamentoViewModel
            {
                Valor = conta.Saldo > 0m ? conta.Saldo : null
            };

            return View(MontarTela(conta, novo));
        }

        // POST: Pagamento/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = nameof(ContaViewModel.Novo))] PagamentoViewModel pagamentoViewModel)
        {
            var idAtendimento = pagamentoViewModel.IdAtendimento ?? 0;

            if (ModelState.IsValid)
            {
                try
                {
                    pagamentoService.Create(PagamentoMapper.ToEntity(pagamentoViewModel));

                    var contaAtualizada = pagamentoService.GetConta(idAtendimento);
                    TempData["Mensagem"] = MensagemDoPagamento(pagamentoViewModel.Valor ?? 0m, contaAtualizada);

                    if (contaAtualizada != null && !string.IsNullOrWhiteSpace(pagamentoViewModel.EmailRecibo))
                    {
                        await EnviarReciboAsync(contaAtualizada, pagamentoViewModel);
                    }

                    return RedirectToAction(nameof(Index), new { idAtendimento });
                }
                catch (ServiceException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }

            var conta = pagamentoService.GetConta(idAtendimento);
            if (conta == null)
            {
                return NotFound();
            }

            return View(nameof(Index), MontarTela(conta, pagamentoViewModel));
        }

        /// <summary>
        /// Junta a conta, os pagamentos já feitos e o formulário de um novo pagamento
        /// </summary>
        private ContaViewModel MontarTela(ContaAtendimentoDTO conta, PagamentoViewModel novo)
        {
            novo.IdAtendimento = conta.IdAtendimento;

            return new ContaViewModel
            {
                Conta = conta,
                Pagamentos = PagamentoMapper.ToViewModel(pagamentoService.GetByAtendimento(conta.IdAtendimento)),
                Novo = novo,
                FormasPagamento = new SelectList(
                    formaPagamentoService.GetAll().OrderBy(forma => forma.Nome),
                    "Id",
                    "Nome",
                    novo.IdFormaPagamento)
            };
        }

        /// <summary>
        /// Manda o recibo para o e-mail informado. Se o envio falhar, o pagamento continua
        /// registrado e a tela avisa que o recibo não foi enviado.
        /// </summary>
        private async Task EnviarReciboAsync(ContaAtendimentoDTO conta, PagamentoViewModel pagamentoViewModel)
        {
            var email = pagamentoViewModel.EmailRecibo!.Trim();
            var formaPagamento = formaPagamentoService.Get(pagamentoViewModel.IdFormaPagamento ?? 0)?.Nome ?? "—";

            try
            {
                await emailSender.SendEmailAsync(
                    email,
                    ReciboEmail.Assunto(conta),
                    ReciboEmail.Corpo(conta, formaPagamento, pagamentoViewModel.Valor ?? 0m, DateTime.Now));

                TempData["Mensagem"] = $"{TempData["Mensagem"]} Recibo enviado para {email}.";
            }
            catch (Exception ex) when (ex is SmtpException or InvalidOperationException or FormatException)
            {
                logger.LogWarning(ex, "O recibo do atendimento {IdAtendimento} não foi enviado por e-mail.", conta.IdAtendimento);
                TempData["Erro"] = "O pagamento foi registrado, mas o recibo não pôde ser enviado por e-mail. Confira o endereço ou a configuração de envio.";
            }
        }

        private static string MensagemDoPagamento(decimal valor, ContaAtendimentoDTO? conta)
        {
            var pago = valor.ToString("C", CulturaBrasil);

            if (conta == null || conta.Saldo == 0m)
            {
                return $"Pagamento de {pago} registrado. A conta está quitada.";
            }

            return $"Pagamento de {pago} registrado. Ainda falta {conta.Saldo.ToString("C", CulturaBrasil)}.";
        }
    }
}
