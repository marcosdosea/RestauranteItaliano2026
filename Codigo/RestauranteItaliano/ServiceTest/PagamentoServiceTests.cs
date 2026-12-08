using Core;
using Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Service.Tests;

[TestClass]
public class PagamentoServiceTests
{
    private const uint AtendimentoComPedidos = 1;
    private const uint AtendimentoFinalizado = 2;
    private const uint AtendimentoSemPedidos = 3;
    private const uint FormaDinheiro = 1;
    private const uint FormaPix = 2;

    private RestauranteContext contexto = null!;
    private DbContextOptions<RestauranteContext> opcoes = null!;
    private IPagamentoService servico = null!;

    private readonly DateTime inicio = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Local);

    [TestInitialize]
    public void Inicializar()
    {
        // um banco diferente para cada teste
        opcoes = new DbContextOptionsBuilder<RestauranteContext>()
            .UseInMemoryDatabase($"Pagamento_{Guid.NewGuid()}")
            .Options;

        contexto = new RestauranteContext(opcoes);

        contexto.Restaurantes.Add(new Restaurante { Id = 1, Nome = "Trattoria Bella Napoli", Cnpj = "11222333000181", IdTipoRestaurante = 1 });

        contexto.Mesas.AddRange(
            new Mesa { Id = 1, Identificacao = "Mesa 1", IdRestaurante = 1 },
            new Mesa { Id = 2, Identificacao = "Mesa 2", IdRestaurante = 1 },
            new Mesa { Id = 3, Identificacao = "Varanda 1", IdRestaurante = 1 });

        contexto.Formapagamentos.AddRange(
            new Formapagamento { Id = FormaDinheiro, Nome = "Dinheiro" },
            new Formapagamento { Id = FormaPix, Nome = "Pix" });

        contexto.Itemcardapios.AddRange(
            new Itemcardapio { Id = 1, Nome = "Lasanha à bolonhesa", Preco = 50m, Ativo = 1, Disponivel = "1", IdRestaurante = 1, IdGrupoCardapio = 1 },
            new Itemcardapio { Id = 2, Nome = "Suco de laranja", Preco = 6.5m, Ativo = 1, Disponivel = "1", IdRestaurante = 1, IdGrupoCardapio = 2 },
            new Itemcardapio { Id = 3, Nome = "Tiramisù", Preco = 25m, Ativo = 1, Disponivel = "1", IdRestaurante = 1, IdGrupoCardapio = 3 });

        contexto.Atendimentos.AddRange(
            NovoAtendimento(AtendimentoComPedidos, 1, "I"),
            NovoAtendimento(AtendimentoFinalizado, 2, "F"),
            NovoAtendimento(AtendimentoSemPedidos, 3, "I"));

        // pedido 1: 2 lasanhas e 2 sucos = R$ 113,00
        // pedido 2: mais 1 suco = R$ 6,50
        // pedido 3: cancelado, não entra na conta
        // subtotal R$ 119,50 + serviço de 10% (R$ 11,95) = total R$ 131,45
        contexto.Pedidos.AddRange(
            NovoPedido(1, AtendimentoComPedidos, "A"),
            NovoPedido(2, AtendimentoComPedidos, "S"),
            NovoPedido(3, AtendimentoComPedidos, "C"),
            NovoPedido(4, AtendimentoFinalizado, "A"));

        contexto.Pedidoitemcardapios.AddRange(
            new Pedidoitemcardapio { IdPedido = 1, IdItemCardapio = 1, Quantidade = 2 },
            new Pedidoitemcardapio { IdPedido = 1, IdItemCardapio = 2, Quantidade = 2 },
            new Pedidoitemcardapio { IdPedido = 2, IdItemCardapio = 2, Quantidade = 1 },
            new Pedidoitemcardapio { IdPedido = 3, IdItemCardapio = 3, Quantidade = 4 },
            new Pedidoitemcardapio { IdPedido = 4, IdItemCardapio = 1, Quantidade = 1 });

        // já foram pagos R$ 31,45 do atendimento 1; falta R$ 100,00
        contexto.Pagamentos.Add(new Pagamento
        {
            IdAtendimento = AtendimentoComPedidos,
            IdFormaPagamento = FormaPix,
            Valor = 31.45m,
            DataHora = inicio.AddMinutes(40)
        });

        contexto.SaveChanges();
        contexto.ChangeTracker.Clear();

        servico = new PagamentoService(contexto);
    }

    [TestCleanup]
    public void Finalizar()
    {
        contexto.Dispose();
    }

    [TestMethod]
    public void GetConta_QuandoAtendimentoTemPedidos_DeveSomarItensSemOsPedidosCancelados()
    {
        // Act
        var conta = servico.GetConta(AtendimentoComPedidos);

        // Assert
        Assert.IsNotNull(conta);
        Assert.AreEqual("Mesa 1", conta.Mesa);
        Assert.AreEqual("Trattoria Bella Napoli", conta.Restaurante);
        Assert.AreEqual(1u, conta.IdRestaurante);
        Assert.AreEqual(119.50m, conta.Subtotal);
        Assert.AreEqual(11.95m, conta.TaxaServico);
        Assert.AreEqual(131.45m, conta.Total);
        Assert.AreEqual(31.45m, conta.TotalPago);
        Assert.AreEqual(100m, conta.Saldo);
        Assert.IsTrue(conta.EmAndamento);
        Assert.IsFalse(conta.Quitada);

        var itens = conta.Itens.ToList();
        Assert.HasCount(2, itens);
        Assert.AreEqual("Lasanha à bolonhesa", itens[0].Nome);
        Assert.AreEqual(2m, itens[0].Quantidade);
        Assert.AreEqual(100m, itens[0].Total);
        Assert.AreEqual("Suco de laranja", itens[1].Nome);
        Assert.AreEqual(3m, itens[1].Quantidade);
        Assert.AreEqual(19.50m, itens[1].Total);
    }

    [TestMethod]
    public void GetConta_QuandoAtendimentoNaoTemPedidos_DeveRetornarContaZerada()
    {
        // Act
        var conta = servico.GetConta(AtendimentoSemPedidos);

        // Assert
        Assert.IsNotNull(conta);
        Assert.IsEmpty(conta.Itens);
        Assert.AreEqual(0m, conta.Total);
        Assert.AreEqual(0m, conta.Saldo);
        Assert.IsFalse(conta.Quitada);
    }

    [TestMethod]
    public void GetConta_QuandoAtendimentoNaoExiste_DeveRetornarNulo()
    {
        // Act
        var conta = servico.GetConta(999);

        // Assert
        Assert.IsNull(conta);
    }

    [TestMethod]
    public void GetByAtendimento_QuandoChamado_DeveRetornarSoOsPagamentosDoAtendimento()
    {
        // Act
        var pagamentos = servico.GetByAtendimento(AtendimentoComPedidos).ToList();

        // Assert
        Assert.HasCount(1, pagamentos);
        Assert.AreEqual(31.45m, pagamentos[0].Valor);
        Assert.AreEqual("Pix", pagamentos[0].IdFormaPagamentoNavigation.Nome);
        Assert.IsEmpty(servico.GetByAtendimento(AtendimentoSemPedidos));
    }

    [TestMethod]
    public void GetTotalPago_QuandoChamado_DeveSomarOsPagamentosDoAtendimento()
    {
        Assert.AreEqual(31.45m, servico.GetTotalPago(AtendimentoComPedidos));
        Assert.AreEqual(0m, servico.GetTotalPago(AtendimentoSemPedidos));
    }

    [TestMethod]
    public void Create_QuandoPagamentoParcialEValido_DeveSalvarEAtualizarOsTotaisDoAtendimento()
    {
        // Arrange
        var antes = DateTime.Now;

        // Act
        var id = servico.Create(NovoPagamento(AtendimentoComPedidos, FormaDinheiro, 40m));

        // Assert
        using var leitura = new RestauranteContext(opcoes);
        var pagamento = leitura.Pagamentos.Single(p => p.Id == id);
        Assert.AreEqual(40m, pagamento.Valor);
        Assert.AreEqual(FormaDinheiro, pagamento.IdFormaPagamento);
        Assert.IsTrue(pagamento.DataHora >= antes);

        var atendimento = leitura.Atendimentos.Single(a => a.Id == AtendimentoComPedidos);
        Assert.AreEqual(119.50m, atendimento.TotalConta);
        Assert.AreEqual(11.95m, atendimento.TotalServico);
        Assert.AreEqual(131.45m, atendimento.Total);
        Assert.AreEqual("I", atendimento.Status);
        Assert.AreEqual(71.45m, servico.GetTotalPago(AtendimentoComPedidos));
    }

    [TestMethod]
    public void Create_QuandoPagaTudoQueFalta_DeveQuitarAConta()
    {
        // Act
        servico.Create(NovoPagamento(AtendimentoComPedidos, FormaDinheiro, 100m));

        // Assert
        var conta = servico.GetConta(AtendimentoComPedidos);
        Assert.IsNotNull(conta);
        Assert.AreEqual(0m, conta.Saldo);
        Assert.IsTrue(conta.Quitada);
    }

    [TestMethod]
    public void Create_QuandoValorPassaDoSaldo_DeveLancarServiceException()
    {
        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servico.Create(NovoPagamento(AtendimentoComPedidos, FormaDinheiro, 100.01m)));

        // Assert
        Assert.Contains("passa do que falta pagar", excecao.Message);
        Assert.AreEqual(1, ContarPagamentos());
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-10)]
    public void Create_QuandoValorNaoEPositivo_DeveLancarServiceException(int valor)
    {
        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servico.Create(NovoPagamento(AtendimentoComPedidos, FormaDinheiro, valor)));

        // Assert
        Assert.AreEqual("O valor do pagamento deve ser maior que zero.", excecao.Message);
        Assert.AreEqual(1, ContarPagamentos());
    }

    [TestMethod]
    public void Create_QuandoValorTemMaisDeDoisDigitosNosCentavos_DeveLancarServiceException()
    {
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servico.Create(NovoPagamento(AtendimentoComPedidos, FormaDinheiro, 10.005m)));

        Assert.AreEqual("O valor do pagamento deve ter no máximo dois dígitos nos centavos.", excecao.Message);
    }

    [TestMethod]
    public void Create_QuandoAtendimentoNaoExiste_DeveLancarServiceException()
    {
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servico.Create(NovoPagamento(999, FormaDinheiro, 10m)));

        Assert.AreEqual("Atendimento não encontrado.", excecao.Message);
    }

    [TestMethod]
    public void Create_QuandoAtendimentoJaFoiFinalizado_DeveLancarServiceException()
    {
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servico.Create(NovoPagamento(AtendimentoFinalizado, FormaDinheiro, 10m)));

        Assert.AreEqual("Só é possível pagar um atendimento que ainda está em andamento.", excecao.Message);
    }

    [TestMethod]
    public void Create_QuandoFormaDePagamentoNaoExiste_DeveLancarServiceException()
    {
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servico.Create(NovoPagamento(AtendimentoComPedidos, 999, 10m)));

        Assert.AreEqual("Forma de pagamento não encontrada.", excecao.Message);
    }

    [TestMethod]
    public void Create_QuandoAtendimentoNaoTemPedidos_DeveLancarServiceException()
    {
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servico.Create(NovoPagamento(AtendimentoSemPedidos, FormaDinheiro, 10m)));

        Assert.AreEqual("Este atendimento ainda não tem pedidos para pagar.", excecao.Message);
    }

    [TestMethod]
    public void Create_QuandoContaJaEstaPaga_DeveLancarServiceException()
    {
        // Arrange
        servico.Create(NovoPagamento(AtendimentoComPedidos, FormaDinheiro, 100m));

        // Act
        var excecao = Assert.ThrowsExactly<ServiceException>(
            () => servico.Create(NovoPagamento(AtendimentoComPedidos, FormaDinheiro, 1m)));

        // Assert
        Assert.AreEqual("A conta deste atendimento já está paga.", excecao.Message);
    }

    [TestMethod]
    public void Create_QuandoPagamentoNulo_DeveLancarArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => servico.Create(null!));
    }

    private int ContarPagamentos()
    {
        using var leitura = new RestauranteContext(opcoes);
        return leitura.Pagamentos.Count();
    }

    private Atendimento NovoAtendimento(uint id, int idMesa, string status)
    {
        return new Atendimento
        {
            Id = id,
            IdMesa = idMesa,
            DataHoraInicio = inicio,
            DataHoraFim = status == "I" ? null : inicio.AddHours(1),
            Status = status,
            TotalConta = 0m,
            TotalServico = 0m,
            TotalDesconto = 0m,
            Total = 0m
        };
    }

    private Pedido NovoPedido(uint id, uint idAtendimento, string status)
    {
        return new Pedido
        {
            Id = id,
            IdAtendimento = idAtendimento,
            IdGarcom = 1,
            DataHoraSolicitacao = inicio.AddMinutes(5),
            DaaHoraAtendimento = inicio.AddMinutes(20),
            Status = status
        };
    }

    private static Pagamento NovoPagamento(uint idAtendimento, uint idFormaPagamento, decimal valor)
    {
        return new Pagamento
        {
            IdAtendimento = idAtendimento,
            IdFormaPagamento = idFormaPagamento,
            Valor = valor
        };
    }
}
