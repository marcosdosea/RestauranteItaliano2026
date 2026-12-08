using Core.DTO;

namespace Core.Service
{
    public interface IPagamentoService
    {
        uint Create(Pagamento pagamento);
        IEnumerable<Pagamento> GetByAtendimento(uint idAtendimento);
        decimal GetTotalPago(uint idAtendimento);
        ContaAtendimentoDto? GetConta(uint idAtendimento);
    }
}
