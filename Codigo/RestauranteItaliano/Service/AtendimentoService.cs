using Core;
using Core.Service;
using Core.DTO;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Service
{
    public class AtendimentoService : IAtendimentoService
    {
        private static readonly CultureInfo CulturaBrasil = CultureInfo.GetCultureInfo("pt-BR");

        private readonly RestauranteContext context;
        private readonly IPagamentoService pagamentoService;

        public AtendimentoService(RestauranteContext context, IPagamentoService pagamentoService)
        {
            this.context = context;
            this.pagamentoService = pagamentoService;
        }

        /// <summary>
        /// Busca o mapa de mesas de um restaurante, indicando se estão
        /// ocupadas e informando os dados do atendimento ativo, se houver.
        /// </summary>
        public IEnumerable<MesaAtendimentoDTO> GetMapaMesas(uint idRestaurante)
        {
            return context.Mesas
                .AsNoTracking()
                .Where(m => m.IdRestaurante == idRestaurante)
                .OrderBy(m => m.Identificacao)
                .Select(m => new MesaAtendimentoDTO
                {
                    IdMesa = m.Id,
                    Identificacao = m.Identificacao,

                    Ocupada = m.Atendimentos
                        .Any(a => a.Status == "I"),

                    IdAtendimento = m.Atendimentos
                        .Where(a => a.Status == "I")
                        .OrderByDescending(a => a.DataHoraInicio)
                        .Select(a => (uint?)a.Id)
                        .FirstOrDefault(),

                    InicioAtendimento = m.Atendimentos
                        .Where(a => a.Status == "I")
                        .OrderByDescending(a => a.DataHoraInicio)
                        .Select(a => (DateTime?)a.DataHoraInicio)
                        .FirstOrDefault()
                });
        }

        /// <summary>
        /// Inicia um atendimento em uma mesa livre e retorna o ID criado.
        /// </summary>
        public uint Iniciar(int idMesa, uint idRestaurante)
        {
            var mesa = context.Mesas.FirstOrDefault(m =>
                m.Id == idMesa &&
                m.IdRestaurante == idRestaurante);

            if (mesa == null)
            {
                throw new ServiceException(
                    "Mesa não encontrada neste restaurante.");
            }

            var jaExisteAtendimentoAtivo = context.Atendimentos.Any(a =>
                a.IdMesa == idMesa &&
                a.Status == "I");

            if (jaExisteAtendimentoAtivo)
            {
                throw new ServiceException(
                    "Esta mesa já possui um atendimento iniciado.");
            }

            var atendimento = new Atendimento
            {
                IdMesa = idMesa,
                DataHoraInicio = DateTime.Now,
                DataHoraFim = null,
                Status = "I",
                TotalConta = 0m,
                TotalServico = 0m,
                TotalDesconto = 0m,
                Total = 0m
            };

            context.Atendimentos.Add(atendimento);
            context.SaveChanges();

            return atendimento.Id;
        }

        /// <summary>
        /// CS12 – Finaliza um atendimento em andamento cuja conta já foi totalmente paga.
        /// A partir daí a mesa fica livre para um novo atendimento.
        /// </summary>
        /// <param name="idAtendimento">Código do atendimento</param>
        /// <exception cref="ServiceException">Quando o atendimento não pode ser finalizado</exception>
        public void Finalizar(uint idAtendimento)
        {
            var atendimento = context.Atendimentos
                .FirstOrDefault(a => a.Id == idAtendimento)
                ?? throw new ServiceException("Atendimento não encontrado.");

            if (atendimento.Status != "I")
            {
                throw new ServiceException(
                    "Só é possível finalizar um atendimento que ainda está em andamento.");
            }

            // a conta é a mesma calculada na tela de pagamento (CS11)
            var conta = pagamentoService.GetConta(idAtendimento)!;

            if (conta.Total <= 0m)
            {
                throw new ServiceException(
                    "Este atendimento ainda não tem uma conta para ser paga.");
            }

            if (!conta.Quitada)
            {
                throw new ServiceException(
                    $"Ainda falta pagar {conta.Saldo.ToString("C", CulturaBrasil)} para finalizar o atendimento.");
            }

            // um pedido cancelado depois do pagamento muda a conta, então os totais são gravados de novo
            atendimento.TotalConta = conta.Subtotal;
            atendimento.TotalServico = conta.TaxaServico;
            atendimento.Total = conta.Total;
            atendimento.DataHoraFim = DateTime.Now;
            atendimento.Status = "F";

            context.SaveChanges();
        }
    }
}