using Core;
using Core.Service;
using Microsoft.EntityFrameworkCore;
using Service;

namespace Service.Tests;

[TestClass]
public class AtendimentoServiceTests
{
    private RestauranteContext contexto = null!;
    private DbContextOptions<RestauranteContext> opcoes = null!;
    private IAtendimentoService servico = null!;

    private readonly DateTime inicioAtendimentoAtivo =
        new(2026, 11, 23, 12, 0, 0);

    [TestInitialize]
    public void Inicializar()
    {
        // Um banco diferente para cada teste
        var nomeBanco = $"Atendimento_{Guid.NewGuid()}";

        opcoes = new DbContextOptionsBuilder<RestauranteContext>()
            .UseInMemoryDatabase(nomeBanco)
            .Options;

        contexto = new RestauranteContext(opcoes);

        // Mesa 1: livre
        // Mesa 2: atendimento iniciado
        // Mesa 3: atendimento cancelado
        // Mesa 4: atendimento finalizado
        contexto.Restaurantes.Add(new Restaurante { Id = 1, Nome = "Trattoria Bella Napoli", Cnpj = "11222333000181", IdTipoRestaurante = 1 });

        contexto.Mesas.AddRange(
            new Mesa { Id = 1, Identificacao = "Mesa 1", IdRestaurante = 1 },
            new Mesa { Id = 2, Identificacao = "Mesa 2", IdRestaurante = 1 },
            new Mesa { Id = 3, Identificacao = "Mesa 3", IdRestaurante = 1 },
            new Mesa { Id = 4, Identificacao = "Mesa 4", IdRestaurante = 1 }
        );

        contexto.Atendimentos.AddRange(
            new Atendimento
            {
                IdMesa = 2,
                DataHoraInicio = inicioAtendimentoAtivo,
                Status = "I",
                TotalConta = 0m,
                TotalServico = 0m,
                TotalDesconto = 0m,
                Total = 0m
            },
            new Atendimento
            {
                IdMesa = 3,
                DataHoraInicio = inicioAtendimentoAtivo.AddHours(-2),
                DataHoraFim = inicioAtendimentoAtivo.AddHours(-1),
                Status = "C",
                TotalConta = 0m,
                TotalServico = 0m,
                TotalDesconto = 0m,
                Total = 0m
            },
            new Atendimento
            {
                IdMesa = 4,
                DataHoraInicio = inicioAtendimentoAtivo.AddHours(-4),
                DataHoraFim = inicioAtendimentoAtivo.AddHours(-3),
                Status = "F",
                TotalConta = 0m,
                TotalServico = 0m,
                TotalDesconto = 0m,
                Total = 0m
            }
        );

        contexto.SaveChanges();
        contexto.ChangeTracker.Clear();

        servico = new AtendimentoService(contexto, new PagamentoService(contexto));
    }

    [TestCleanup]
    public void Finalizar()
    {
        contexto.Dispose();
    }

    [TestMethod]
    public void Iniciar_QuandoMesaEstaLivre_DeveSalvarAtendimentoComValoresIniciais()
    {
        var antesDeIniciar = DateTime.Now;

        var idAtendimento = servico.Iniciar(1, 1u);

        var depoisDeIniciar = DateTime.Now;

        // Usa outro contexto para conferir o que foi salvo no banco InMemory
        using var leitura = new RestauranteContext(opcoes);
        var atendimento = leitura.Atendimentos
            .Single(a => a.Id == idAtendimento);

        Assert.AreEqual(1, atendimento.IdMesa);
        Assert.AreEqual("I", atendimento.Status);
        Assert.IsNull(atendimento.DataHoraFim);
        Assert.IsTrue(
            atendimento.DataHoraInicio >= antesDeIniciar &&
            atendimento.DataHoraInicio <= depoisDeIniciar);
        Assert.AreEqual(0m, atendimento.TotalConta);
        Assert.AreEqual(0m, atendimento.TotalServico);
        Assert.AreEqual(0m, atendimento.TotalDesconto);
        Assert.AreEqual(0m, atendimento.Total);
    }

    [TestMethod]
    public void Iniciar_QuandoMesaNaoExiste_DeveLancarServiceException()
    {
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servico.Iniciar(999, 1u));

        Assert.AreEqual("Mesa não encontrada neste restaurante.", excecao.Message);

        using var leitura = new RestauranteContext(opcoes);
        Assert.AreEqual(3, leitura.Atendimentos.Count());
    }

    [TestMethod]
    public void Iniciar_QuandoMesaJaTemAtendimentoAtivo_DeveLancarServiceException()
    {
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servico.Iniciar(2, 1u));

        Assert.AreEqual(
            "Esta mesa já possui um atendimento iniciado.",
            excecao.Message);

        using var leitura = new RestauranteContext(opcoes);
        Assert.AreEqual(3, leitura.Atendimentos.Count());
    }

    [TestMethod]
    public void Iniciar_QuandoAtendimentoAnteriorFoiCancelado_DevePermitirNovo()
    {
        var idAtendimento = servico.Iniciar(3, 1u);

        using var leitura = new RestauranteContext(opcoes);
        var novoAtendimento = leitura.Atendimentos
            .Single(a => a.Id == idAtendimento);

        Assert.AreEqual(3, novoAtendimento.IdMesa);
        Assert.AreEqual("I", novoAtendimento.Status);
    }

    [TestMethod]
    public void Iniciar_QuandoAtendimentoAnteriorFoiFinalizado_DevePermitirNovo()
    {
        var idAtendimento = servico.Iniciar(4, 1u);

        using var leitura = new RestauranteContext(opcoes);
        var novoAtendimento = leitura.Atendimentos
            .Single(a => a.Id == idAtendimento);

        Assert.AreEqual(4, novoAtendimento.IdMesa);
        Assert.AreEqual("I", novoAtendimento.Status);
    }

    [TestMethod]
    public void GetMapaMesas_DeveIndicarMesasLivresEOcupadas()
    {
        // ToList materializa a consulta no teste, para podermos verificar os resultados
        var mapa = servico.GetMapaMesas(1u).ToList();

        var mesaLivre = mapa.Single(m => m.IdMesa == 1);
        var mesaOcupada = mapa.Single(m => m.IdMesa == 2);
        var mesaCancelada = mapa.Single(m => m.IdMesa == 3);
        var mesaFinalizada = mapa.Single(m => m.IdMesa == 4);

        Assert.IsFalse(mesaLivre.Ocupada);
        Assert.IsNull(mesaLivre.InicioAtendimento);

        Assert.IsTrue(mesaOcupada.Ocupada);
        Assert.AreEqual(
            inicioAtendimentoAtivo,
            mesaOcupada.InicioAtendimento);

        Assert.IsFalse(mesaCancelada.Ocupada);
        Assert.IsFalse(mesaFinalizada.Ocupada);
    }

    [TestMethod]
    public void Finalizar_QuandoContaEstaQuitada_DeveEncerrarAtendimentoEGravarTotais()
    {
        // Arrange
        var idAtendimento = RegistrarConsumo(valorPago: 55m);
        var antes = DateTime.Now;

        // Act
        servico.Finalizar(idAtendimento);

        // Assert
        using var leitura = new RestauranteContext(opcoes);
        var atendimento = leitura.Atendimentos.Single(a => a.Id == idAtendimento);

        Assert.AreEqual("F", atendimento.Status);
        Assert.IsTrue(atendimento.DataHoraFim >= antes && atendimento.DataHoraFim <= DateTime.Now);
        Assert.AreEqual(50m, atendimento.TotalConta);
        Assert.AreEqual(5m, atendimento.TotalServico);
        Assert.AreEqual(55m, atendimento.Total);
    }

    [TestMethod]
    public void Finalizar_QuandoContaEstaQuitada_DeveLiberarMesaParaNovoAtendimento()
    {
        // Arrange
        var idAtendimento = RegistrarConsumo(valorPago: 55m);

        // Act
        servico.Finalizar(idAtendimento);

        // Assert
        Assert.IsFalse(servico.GetMapaMesas(1u).Single(m => m.IdMesa == 2).Ocupada);
        Assert.AreNotEqual(idAtendimento, servico.Iniciar(2, 1u));
    }

    [TestMethod]
    public void Finalizar_QuandoPagamentoEhParcial_DeveLancarServiceException()
    {
        // Arrange
        var idAtendimento = RegistrarConsumo(valorPago: 30m);

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servico.Finalizar(idAtendimento));

        // Assert
        Assert.Contains("25,00", excecao.Message);
        using var leitura = new RestauranteContext(opcoes);
        var atendimento = leitura.Atendimentos.Single(a => a.Id == idAtendimento);
        Assert.AreEqual("I", atendimento.Status);
        Assert.IsNull(atendimento.DataHoraFim);
    }

    [TestMethod]
    public void Finalizar_QuandoNaoHaPedidos_DeveLancarServiceException()
    {
        // Arrange
        var idAtendimento = contexto.Atendimentos.Single(a => a.Status == "I").Id;

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servico.Finalizar(idAtendimento));

        // Assert
        Assert.AreEqual("Este atendimento ainda não tem uma conta para ser paga.", excecao.Message);
    }

    [TestMethod]
    public void Finalizar_QuandoAtendimentoNaoExiste_DeveLancarServiceException()
    {
        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servico.Finalizar(999));

        // Assert
        Assert.AreEqual("Atendimento não encontrado.", excecao.Message);
    }

    [TestMethod]
    public void Finalizar_QuandoAtendimentoJaFoiEncerrado_DeveLancarServiceException()
    {
        // Arrange
        var idAtendimento = contexto.Atendimentos.Single(a => a.Status == "F").Id;

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(() => servico.Finalizar(idAtendimento));

        // Assert
        Assert.AreEqual("Só é possível finalizar um atendimento que ainda está em andamento.", excecao.Message);
    }

    /// <summary>
    /// Dá ao atendimento da mesa 2 um pedido de R$ 50,00 (R$ 55,00 com o serviço) e um pagamento
    /// </summary>
    private uint RegistrarConsumo(decimal valorPago)
    {
        var idAtendimento = contexto.Atendimentos.Single(a => a.Status == "I").Id;

        contexto.Itemcardapios.Add(new Itemcardapio { Id = 1, Nome = "Lasanha", Preco = 50m, Ativo = 1, Disponivel = "1", IdRestaurante = 1, IdGrupoCardapio = 1 });
        contexto.Pedidos.Add(new Pedido { Id = 1, IdAtendimento = idAtendimento, IdGarcom = 1, Status = "A" });
        contexto.Pedidoitemcardapios.Add(new Pedidoitemcardapio { IdPedido = 1, IdItemCardapio = 1, Quantidade = 1 });
        contexto.Pagamentos.Add(new Pagamento { IdAtendimento = idAtendimento, IdFormaPagamento = 1, Valor = valorPago, DataHora = inicioAtendimentoAtivo });
        contexto.SaveChanges();
        contexto.ChangeTracker.Clear();

        return idAtendimento;
    }
}