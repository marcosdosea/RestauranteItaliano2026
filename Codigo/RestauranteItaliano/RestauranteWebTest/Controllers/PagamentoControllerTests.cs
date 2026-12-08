using System.Net.Mail;
using Core;
using Core.DTO;
using Core.Service;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RestauranteWeb.Models;

namespace RestauranteWeb.Controllers.Tests;

[TestClass]
public class PagamentoControllerTests
{
    private const uint IdAtendimento = 7;

    private Mock<IPagamentoService> pagamentoServiceMock = null!;
    private Mock<IFormaPagamentoService> formaPagamentoServiceMock = null!;
    private Mock<IEmailSender> emailSenderMock = null!;
    private PagamentoController controller = null!;

    [TestInitialize]
    public void Inicializar()
    {
        pagamentoServiceMock = new Mock<IPagamentoService>();
        formaPagamentoServiceMock = new Mock<IFormaPagamentoService>();
        emailSenderMock = new Mock<IEmailSender>();

        pagamentoServiceMock
            .Setup(service => service.GetConta(IdAtendimento))
            .Returns(ObterConta(totalPago: 30m));

        pagamentoServiceMock
            .Setup(service => service.GetConta(999))
            .Returns((ContaAtendimentoDTO?)null);

        pagamentoServiceMock
            .Setup(service => service.GetByAtendimento(IdAtendimento))
            .Returns(new List<Pagamento>
            {
                new()
                {
                    Id = 1,
                    IdAtendimento = IdAtendimento,
                    IdFormaPagamento = 2,
                    Valor = 30m,
                    DataHora = new DateTime(2026, 12, 8, 13, 0, 0, DateTimeKind.Local),
                    IdFormaPagamentoNavigation = new Formapagamento { Id = 2, Nome = "Pix" }
                }
            });

        formaPagamentoServiceMock
            .Setup(service => service.GetAll())
            .Returns(new List<Formapagamento>
            {
                new() { Id = 1, Nome = "Dinheiro" },
                new() { Id = 2, Nome = "Pix" }
            });

        formaPagamentoServiceMock
            .Setup(service => service.Get(1))
            .Returns(new Formapagamento { Id = 1, Nome = "Dinheiro" });

        controller = new PagamentoController(
            pagamentoServiceMock.Object,
            formaPagamentoServiceMock.Object,
            emailSenderMock.Object,
            NullLogger<PagamentoController>.Instance);

        // os avisos das telas são guardados no TempData
        controller.TempData = new TempDataDictionary(
            new DefaultHttpContext(),
            Mock.Of<ITempDataProvider>());
    }

    [TestCleanup]
    public void Finalizar()
    {
        controller.Dispose();
    }

    [TestMethod]
    public void Index_QuandoAtendimentoExiste_DeveMostrarContaComSaldoPreenchido()
    {
        // Act
        var resultado = controller.Index(IdAtendimento);

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var tela = Assert.IsInstanceOfType<ContaViewModel>(viewResult.ViewData.Model);

        Assert.AreEqual("Mesa 4", tela.Conta.Mesa);
        Assert.AreEqual(80m, tela.Novo.Valor);
        Assert.AreEqual(IdAtendimento, tela.Novo.IdAtendimento);
        Assert.IsTrue(tela.AceitaPagamento);
        Assert.IsNotNull(tela.FormasPagamento);
        Assert.HasCount(2, tela.FormasPagamento);

        var pagamentos = tela.Pagamentos.ToList();
        Assert.HasCount(1, pagamentos);
        Assert.AreEqual("Pix", pagamentos[0].NomeFormaPagamento);
    }

    [TestMethod]
    public void Index_QuandoAtendimentoNaoExiste_DeveRetornarNotFound()
    {
        var resultado = controller.Index(999);

        Assert.IsInstanceOfType<NotFoundResult>(resultado);
    }

    [TestMethod]
    public void Index_QuandoSemAtendimento_DeveVoltarParaOMapaDoSalao()
    {
        var resultado = controller.Index(null);

        var redirect = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual("Index", redirect.ActionName);
        Assert.AreEqual("Atendimento", redirect.ControllerName);
    }

    [TestMethod]
    public async Task Create_QuandoPagamentoValido_DeveSalvarERedirecionarParaAConta()
    {
        // Act
        var resultado = await controller.Create(NovoPagamento(50m));

        // Assert
        var redirect = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual("Index", redirect.ActionName);
        Assert.IsNotNull(redirect.RouteValues);
        Assert.AreEqual(IdAtendimento, redirect.RouteValues["idAtendimento"]);

        pagamentoServiceMock.Verify(
            service => service.Create(It.Is<Pagamento>(p =>
                p.IdAtendimento == IdAtendimento && p.IdFormaPagamento == 1 && p.Valor == 50m)),
            Times.Once);
        Assert.IsNotNull(controller.TempData["Mensagem"]);
        emailSenderMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Create_QuandoInformaEmail_DeveEnviarORecibo()
    {
        // Arrange
        var pagamento = NovoPagamento(50m);
        pagamento.EmailRecibo = "cliente@exemplo.com";

        // Act
        var resultado = await controller.Create(pagamento);

        // Assert
        Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        emailSenderMock.Verify(
            sender => sender.SendEmailAsync(
                "cliente@exemplo.com",
                It.Is<string>(assunto => assunto.Contains("Mesa 4")),
                It.Is<string>(corpo => corpo.Contains("Dinheiro"))),
            Times.Once);
        Assert.Contains("Recibo enviado", controller.TempData["Mensagem"]?.ToString() ?? string.Empty);
        Assert.IsNull(controller.TempData["Erro"]);
    }

    [TestMethod]
    public async Task Create_QuandoEnvioDoReciboFalha_DeveManterOPagamentoEAvisar()
    {
        // Arrange
        emailSenderMock
            .Setup(sender => sender.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new SmtpException("servidor fora do ar"));

        var pagamento = NovoPagamento(50m);
        pagamento.EmailRecibo = "cliente@exemplo.com";

        // Act
        var resultado = await controller.Create(pagamento);

        // Assert
        Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        pagamentoServiceMock.Verify(service => service.Create(It.IsAny<Pagamento>()), Times.Once);
        Assert.IsNotNull(controller.TempData["Erro"]);
    }

    [TestMethod]
    public async Task Create_QuandoServicoRecusa_DeveVoltarParaAContaComOErro()
    {
        // Arrange
        pagamentoServiceMock
            .Setup(service => service.Create(It.IsAny<Pagamento>()))
            .Throws(new ServiceException("O valor passa do que falta pagar na conta (R$ 80,00)."));

        // Act
        var resultado = await controller.Create(NovoPagamento(500m));

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        Assert.AreEqual("Index", viewResult.ViewName);
        Assert.IsInstanceOfType<ContaViewModel>(viewResult.ViewData.Model);
        Assert.IsFalse(controller.ModelState.IsValid);
        emailSenderMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Create_QuandoModeloInvalido_NaoDeveChamarOServico()
    {
        // Arrange
        controller.ModelState.AddModelError("Valor", "Informe o valor do pagamento.");

        // Act
        var resultado = await controller.Create(NovoPagamento(0m));

        // Assert
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        Assert.AreEqual("Index", viewResult.ViewName);
        pagamentoServiceMock.Verify(service => service.Create(It.IsAny<Pagamento>()), Times.Never);
    }

    [TestMethod]
    public async Task Create_QuandoAtendimentoNaoExiste_DeveRetornarNotFound()
    {
        // Arrange
        controller.ModelState.AddModelError("Valor", "Informe o valor do pagamento.");
        var pagamento = NovoPagamento(10m);
        pagamento.IdAtendimento = 999;

        // Act
        var resultado = await controller.Create(pagamento);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(resultado);
    }

    private static PagamentoViewModel NovoPagamento(decimal valor)
    {
        return new PagamentoViewModel
        {
            IdAtendimento = IdAtendimento,
            IdFormaPagamento = 1,
            Valor = valor
        };
    }

    private static ContaAtendimentoDTO ObterConta(decimal totalPago)
    {
        return new ContaAtendimentoDTO
        {
            IdAtendimento = IdAtendimento,
            IdRestaurante = 1,
            Mesa = "Mesa 4",
            Restaurante = "Trattoria Bella Napoli",
            Inicio = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Local),
            Status = "I",
            Itens = new List<ItemContaDTO>
            {
                new() { Nome = "Lasanha à bolonhesa", Quantidade = 2, PrecoUnitario = 50m }
            },
            Subtotal = 100m,
            TaxaServico = 10m,
            Total = 110m,
            TotalPago = totalPago
        };
    }
}
