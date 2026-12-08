using Core;
using Mapster;
using RestauranteWeb.Models;

namespace RestauranteWeb.Mapper
{
    public static class PagamentoMapper
    {
        static PagamentoMapper()
        {
            TypeAdapterConfig<PagamentoViewModel, Pagamento>.NewConfig()
                .Map(destino => destino.Id, origem => origem.Id ?? 0)
                .Map(destino => destino.IdAtendimento, origem => origem.IdAtendimento ?? 0)
                .Map(destino => destino.IdFormaPagamento, origem => origem.IdFormaPagamento ?? 0)
                .Map(destino => destino.Valor, origem => origem.Valor ?? 0m)
                .Ignore(destino => destino.IdAtendimentoNavigation)
                .Ignore(destino => destino.IdFormaPagamentoNavigation);

            TypeAdapterConfig<Pagamento, PagamentoViewModel>.NewConfig()
                .Map(
                    destino => destino.NomeFormaPagamento,
                    origem => origem.IdFormaPagamentoNavigation != null
                        ? origem.IdFormaPagamentoNavigation.Nome
                        : null)
                .Ignore(destino => destino.EmailRecibo);
        }

        public static Pagamento ToEntity(PagamentoViewModel pagamentoViewModel)
        {
            return pagamentoViewModel.Adapt<Pagamento>();
        }

        public static PagamentoViewModel ToViewModel(Pagamento pagamento)
        {
            return pagamento.Adapt<PagamentoViewModel>();
        }

        public static IEnumerable<PagamentoViewModel> ToViewModel(IEnumerable<Pagamento> pagamentos)
        {
            return pagamentos.Adapt<IEnumerable<PagamentoViewModel>>();
        }
    }
}
