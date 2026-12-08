using Core.DTO;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace RestauranteWeb.Models
{
    /// <summary>
    /// Tela da conta da mesa (CS11): a conta do atendimento, os pagamentos já feitos
    /// e o formulário de um novo pagamento
    /// </summary>
    public class ContaViewModel
    {
        public ContaAtendimentoDto Conta { get; set; } = new();

        public IEnumerable<PagamentoViewModel> Pagamentos { get; set; } = new List<PagamentoViewModel>();

        public PagamentoViewModel Novo { get; set; } = new();

        public SelectList? FormasPagamento { get; set; }

        /// <summary>A conta aceita pagamento enquanto o atendimento está aberto e ainda falta pagar</summary>
        public bool AceitaPagamento => Conta.EmAndamento && Conta.Saldo > 0m;
    }
}
