using Core.Service;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace RestauranteWeb.Controllers.Tests;

[TestClass]
public class AtendimentoControllerTests
{
    private Mock<IAtendimentoService> atendimentoServiceMock = null!;
    private AtendimentoController controller = null!;

    [TestInitialize]
    public void Inicializar()
    {
        atendimentoServiceMock = new Mock<IAtendimentoService>();

        controller = new AtendimentoController(
            atendimentoServiceMock.Object,
            Mock.Of<IRestauranteService>());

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
    public void Finalizar_QuandoServicoAceita_DeveVoltarAoMapaComAviso()
    {
        // Act
        var resultado = controller.Finalizar(7, 1);

        // Assert
        var redirecionamento = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual("Index", redirecionamento.ActionName);
        Assert.IsNull(redirecionamento.ControllerName);
        Assert.AreEqual(1u, redirecionamento.RouteValues!["idRestaurante"]);
        Assert.AreEqual("Atendimento finalizado. A mesa está livre.", controller.TempData["Mensagem"]);
        atendimentoServiceMock.Verify(service => service.Finalizar(7), Times.Once);
    }

    [TestMethod]
    public void Finalizar_QuandoServicoRecusa_DeveVoltarAContaComErro()
    {
        // Arrange
        atendimentoServiceMock
            .Setup(service => service.Finalizar(7))
            .Throws(new ServiceException("Ainda falta pagar."));

        // Act
        var resultado = controller.Finalizar(7, 1);

        // Assert
        var redirecionamento = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual("Pagamento", redirecionamento.ControllerName);
        Assert.AreEqual(7u, redirecionamento.RouteValues!["idAtendimento"]);
        Assert.AreEqual("Ainda falta pagar.", controller.TempData["Erro"]);
    }
}
