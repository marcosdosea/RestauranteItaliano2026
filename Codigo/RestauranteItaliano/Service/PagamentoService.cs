using System.Globalization;
using Core;
using Core.DTO;
using Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Service
{
    /// <summary>
    /// CS11 – Fazer pagamento de um atendimento: registra pagamentos parciais ou totais
    /// da conta de uma mesa e calcula quanto ainda falta pagar.
    /// </summary>
    public class PagamentoService : IPagamentoService
    {
        /// <summary>Taxa de serviço cobrada sobre o subtotal da conta (10%)</summary>
        public const decimal PercentualServico = 0.10m;

        private const string StatusIniciado = "I";
        private const string StatusPedidoCancelado = "C";

        private static readonly CultureInfo CulturaBrasil = CultureInfo.GetCultureInfo("pt-BR");

        private readonly RestauranteContext context;

        public PagamentoService(RestauranteContext context)
        {
            this.context = context;
        }

        /// <summary>
        /// Registra um pagamento, parcial ou total, de um atendimento em andamento.
        /// O valor não pode passar do que falta pagar na conta.
        /// </summary>
        /// <param name="pagamento">Dados do pagamento (atendimento, forma de pagamento e valor)</param>
        /// <returns>Código do pagamento registrado</returns>
        /// <exception cref="ServiceException">Quando alguma regra do pagamento não é atendida</exception>
        public uint Create(Pagamento pagamento)
        {
            ArgumentNullException.ThrowIfNull(pagamento);

            if (pagamento.Valor <= 0m)
            {
                throw new ServiceException("O valor do pagamento deve ser maior que zero.");
            }

            if (decimal.Round(pagamento.Valor, 2) != pagamento.Valor)
            {
                throw new ServiceException("O valor do pagamento deve ter no máximo dois dígitos nos centavos.");
            }

            var atendimento = context.Atendimentos
                .FirstOrDefault(a => a.Id == pagamento.IdAtendimento)
                ?? throw new ServiceException("Atendimento não encontrado.");

            if (atendimento.Status != StatusIniciado)
            {
                throw new ServiceException("Só é possível pagar um atendimento que ainda está em andamento.");
            }

            if (!context.Formapagamentos.Any(f => f.Id == pagamento.IdFormaPagamento))
            {
                throw new ServiceException("Forma de pagamento não encontrada.");
            }

            var subtotal = CalcularSubtotal(atendimento.Id);

            if (subtotal <= 0m)
            {
                throw new ServiceException("Este atendimento ainda não tem pedidos para pagar.");
            }

            var taxaServico = CalcularTaxaServico(subtotal);
            var total = subtotal + taxaServico - atendimento.TotalDesconto;
            var saldo = total - GetTotalPago(atendimento.Id);

            if (saldo <= 0m)
            {
                throw new ServiceException("A conta deste atendimento já está paga.");
            }

            if (pagamento.Valor > saldo)
            {
                throw new ServiceException(
                    $"O valor passa do que falta pagar na conta ({saldo.ToString("C", CulturaBrasil)}).");
            }

            // os totais do atendimento acompanham a conta a cada pagamento
            atendimento.TotalConta = subtotal;
            atendimento.TotalServico = taxaServico;
            atendimento.Total = total;

            pagamento.DataHora = DateTime.Now;

            context.Pagamentos.Add(pagamento);
            context.SaveChanges();

            return pagamento.Id;
        }

        /// <summary>
        /// Busca os pagamentos de um atendimento, do mais antigo para o mais recente
        /// </summary>
        /// <param name="idAtendimento">Código do atendimento</param>
        /// <returns>Consulta com os pagamentos e a forma de pagamento de cada um</returns>
        public IEnumerable<Pagamento> GetByAtendimento(uint idAtendimento)
        {
            return context.Pagamentos
                .Include(p => p.IdFormaPagamentoNavigation)
                .AsNoTracking()
                .Where(p => p.IdAtendimento == idAtendimento)
                .OrderBy(p => p.DataHora)
                .ThenBy(p => p.Id);
        }

        /// <summary>
        /// Soma o que já foi pago em um atendimento
        /// </summary>
        /// <param name="idAtendimento">Código do atendimento</param>
        /// <returns>Total pago até agora</returns>
        public decimal GetTotalPago(uint idAtendimento)
        {
            return context.Pagamentos
                .Where(p => p.IdAtendimento == idAtendimento)
                .Sum(p => p.Valor);
        }

        /// <summary>
        /// Monta a conta de um atendimento: os itens consumidos nos pedidos que não foram
        /// cancelados, o subtotal, a taxa de serviço, o desconto, o total e o que já foi pago.
        /// </summary>
        /// <param name="idAtendimento">Código do atendimento</param>
        /// <returns>A conta, ou nulo quando o atendimento não existe</returns>
        public ContaAtendimentoDTO? GetConta(uint idAtendimento)
        {
            var conta = context.Atendimentos
                .AsNoTracking()
                .Where(a => a.Id == idAtendimento)
                .Select(a => new ContaAtendimentoDTO
                {
                    IdAtendimento = a.Id,
                    IdRestaurante = a.IdMesaNavigation.IdRestaurante,
                    Mesa = a.IdMesaNavigation.Identificacao,
                    Restaurante = a.IdMesaNavigation.IdRestauranteNavigation.Nome,
                    Inicio = a.DataHoraInicio,
                    Status = a.Status,
                    Desconto = a.TotalDesconto
                })
                .FirstOrDefault();

            if (conta == null)
            {
                return null;
            }

            conta.Itens = ItensConsumidos(idAtendimento)
                .GroupBy(i => new { i.IdItemCardapio, i.IdItemCardapioNavigation.Nome, i.IdItemCardapioNavigation.Preco })
                .OrderBy(grupo => grupo.Key.Nome)
                .Select(grupo => new ItemContaDTO
                {
                    Nome = grupo.Key.Nome,
                    PrecoUnitario = grupo.Key.Preco ?? 0m,
                    Quantidade = grupo.Sum(i => i.Quantidade)
                });

            conta.Subtotal = CalcularSubtotal(idAtendimento);
            conta.TaxaServico = CalcularTaxaServico(conta.Subtotal);
            conta.Total = conta.Subtotal + conta.TaxaServico - conta.Desconto;
            conta.TotalPago = GetTotalPago(idAtendimento);

            return conta;
        }

        /// <summary>
        /// Itens dos pedidos do atendimento que não foram cancelados
        /// </summary>
        private IQueryable<Pedidoitemcardapio> ItensConsumidos(uint idAtendimento)
        {
            return context.Pedidoitemcardapios
                .AsNoTracking()
                .Where(i => i.IdPedidoNavigation.IdAtendimento == idAtendimento &&
                            i.IdPedidoNavigation.Status != StatusPedidoCancelado);
        }

        private decimal CalcularSubtotal(uint idAtendimento)
        {
            return ItensConsumidos(idAtendimento)
                .Sum(i => i.Quantidade * (i.IdItemCardapioNavigation.Preco ?? 0m));
        }

        private static decimal CalcularTaxaServico(decimal subtotal)
        {
            return decimal.Round(subtotal * PercentualServico, 2, MidpointRounding.AwayFromZero);
        }
    }
}
